using System.Text.Json;
using web.Data.Models;
using web.Extensions;
using web.Infrastructure.Time;
using web.Managers.Recipes.Dtos;
using web.Managers.Recipes.Interfaces;
using web.Managers.Recipes.Rules;
using web.Repositories.RecipeBookSnapshots.Dtos;
using web.Repositories.RecipeBookSnapshots.Interfaces;
using GetAllCategoriesRequestDto = web.Services.Mambeno.Dtos.GetAllCategoriesRequestDto;
using web.Services.Mambeno.Interface;
using web.Services.RecipeBook;
using web.Services.RecipeBook.Interfaces;

namespace web.Managers.Recipes;

/// <param name="mambeno">
/// Creates the Mambeno client for one call. The client needs a valid address when it is created, and the inspiration may be without
/// one, so it is only created once <see cref="MambenoSetup"/> says it is set up (Program.cs).
/// </param>
public sealed class RecipeManager(
    IRecipeBookService recipeBook,
    Func<IMambeno> mambeno,
    IConfiguration configuration,
    IRecipeBookSnapshotRepository snapshotRepository,
    IHubClock clock,
    ILogger<RecipeManager> logger) : IRecipeManager
{
    private static readonly StringComparer TitleOrder = StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true);

    // One call to the recipe book at a time, so a refresh never overwrites a write that finished meanwhile.
    private readonly SemaphoreSlim gate = new(1, 1);

    // In memory, LastSuccess is in the household's time. In app.db it is UTC.
    private volatile RecipeBookSnapshotDto snapshot = RecipeBookSnapshotDto.Empty;
    private volatile RecipeSyncStatus status = RecipeSyncStatus.Never;
    private volatile bool isConfigured;
    private volatile bool hasInspiration;

    // Mambeno pictures being copied into the recipe book, per recipe, so one recipe never gets two copies at once.
    private readonly Lock pictureLock = new();
    private readonly Dictionary<int, Task> pictureCopies = [];

    public event Action? Changed;

    public bool IsConfigured => isConfigured;

    public bool HasInspiration => hasInspiration;

    public RecipeSyncStatus Status => status;

    public bool HasData => snapshot.LastSuccess is not null;

    public IReadOnlyList<RecipeDto> Recipes => snapshot.Recipes;

    public IReadOnlyList<RecipeCategoryDto> Categories => snapshot.Lookups.Categories;

    public RecipeLookupsDto Lookups => snapshot.Lookups;

    public RecipeDto? Find(int id) => snapshot.Recipes.FirstOrDefault(r => r.Id == id);

    public RecipeCategoryDto? FindCategory(int id) => snapshot.Lookups.Categories.FirstOrDefault(c => c.Id == id);

    public IReadOnlyList<RecipeDto> Search(RecipeQuery query) => RecipeSearch.Apply(snapshot.Recipes, query);

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var stored = await snapshotRepository.GetAsync(cancellationToken) ?? RecipeBookSnapshotDto.Empty;
            snapshot = stored with { LastSuccess = stored.LastSuccess is { } last ? TimeZoneInfo.ConvertTime(last, clock.TimeZone) : null };
        }
        catch (JsonException ex)
        {
            // Only a copy: the next refresh fetches everything again.
            logger.LogWarning(ex, "The local copy of the recipe book could not be read and is fetched again");
            snapshot = RecipeBookSnapshotDto.Empty;
        }

        status = RecipeSyncStatus.Never with { LastSuccess = snapshot.LastSuccess };
        await CheckConfigurationAsync(cancellationToken);
        NotifyChanged();
    }

    // ------------------------------------------------------------------ refresh

    public async Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!await CheckConfigurationAsync(cancellationToken))
            {
                SetStatus(status with { Problem = RecipeBookProblem.NotConfigured });
                return false;
            }

            SetStatus(status with { IsRefreshing = true, LastAttempt = clock.Now });
            try
            {
                var lookups = await recipeBook.GetLookupsAsync(cancellationToken);
                var recipes = await recipeBook.GetAllRecipesAsync(cancellationToken: cancellationToken);
                await SaveAsync(new RecipeBookSnapshotDto
                {
                    Recipes = Sorted(recipes.Select(r => r.ToRecipe())),
                    Lookups = SortedLookups(lookups.ToLookups()),
                    LastSuccess = clock.Now,
                });
                SetStatus(new RecipeSyncStatus { LastSuccess = snapshot.LastSuccess, LastAttempt = status.LastAttempt });
                return true;
            }
            catch (RecipeBookException ex)
            {
                logger.LogWarning(ex, "Could not refresh the recipe book ({Problem}, {StatusCode})", ex.Problem, (int?)ex.UpstreamStatusCode);
                SetStatus(status with { IsRefreshing = false, Problem = ex.Problem });
                return false;
            }
            catch (OperationCanceledException)
            {
                SetStatus(status with { IsRefreshing = false });
                throw;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public Task<RecipeDto?> ReloadRecipeAsync(int id, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            var recipe = (await recipeBook.GetRecipeAsync(id, cancellationToken))?.ToRecipe();
            return (recipe, recipe is null ? Without(snapshot, id) : WithRecipe(snapshot, recipe));
        });

    // ------------------------------------------------------------------ recipes

    public Task<RecipeDto> CreateRecipeAsync(RecipeDraft draft, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            var recipe = (await recipeBook.CreateRecipeAsync(draft.ToRequest(), cancellationToken)).ToRecipe();
            return (recipe, await WithFreshLookupsAsync(WithRecipe(snapshot, recipe), cancellationToken));
        });

    public Task<RecipeDto> UpdateRecipeAsync(int id, RecipeDraft draft, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            var recipe = (await recipeBook.UpdateRecipeAsync(id, draft.ToRequest(), cancellationToken)).ToRecipe();
            return (recipe, await WithFreshLookupsAsync(WithRecipe(snapshot, recipe), cancellationToken));
        });

    public Task<RecipeDto?> DeleteRecipeAsync(int id, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            var deleted = Find(id);
            try
            {
                await recipeBook.DeleteRecipeAsync(id, cancellationToken);
            }
            catch (RecipeBookException ex) when (ex.Problem == RecipeBookProblem.NotFound)
            {
                // Someone else deleted it first: same result.
            }

            return (deleted, await WithFreshLookupsAsync(Without(snapshot, id), cancellationToken));
        });

    public Task<RecipeDto> RestoreRecipeAsync(RecipeDto deleted, CancellationToken cancellationToken = default) =>
        CreateRecipeAsync(RecipeDraft.From(deleted), cancellationToken);

    public Task<RecipeDto> SetRecipeImageAsync(int id, Stream image, string fileName, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            var recipe = (await recipeBook.SetRecipeImageAsync(id, image, fileName, cancellationToken)).ToRecipe();
            return (recipe, WithRecipe(snapshot, recipe));
        });

    public Task RemoveRecipeImageAsync(int id, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            await recipeBook.RemoveRecipeImageAsync(id, cancellationToken);
            var next = Find(id) is { } recipe ? WithRecipe(snapshot, recipe with { ImageUrl = null }) : snapshot;
            return (true, next);
        });

    // ------------------------------------------------------------------ categories

    public Task<RecipeCategoryDto> CreateCategoryAsync(RecipeCategoryDraft draft, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            var category = (await recipeBook.CreateCategoryAsync(draft.ToRequest(), cancellationToken)).ToCategory();
            return (category, await WithFreshLookupsAsync(snapshot, cancellationToken));
        });

    public Task<RecipeCategoryDto> UpdateCategoryAsync(int id, RecipeCategoryDraft draft, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            var category = (await recipeBook.UpdateCategoryAsync(id, draft.ToRequest(), cancellationToken)).ToCategory();
            var recipes = snapshot.Recipes.Select(r => r.CategoryId == id ? r with { Category = category.Name, CategoryIcon = category.Icon } : r);
            return (category, await WithFreshLookupsAsync(snapshot with { Recipes = Sorted(recipes) }, cancellationToken));
        });

    public Task<RecipeCategoryDto?> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default) =>
        WriteAsync(async () =>
        {
            var deleted = FindCategory(id);
            try
            {
                await recipeBook.DeleteCategoryAsync(id, cancellationToken);
            }
            catch (RecipeBookException ex) when (ex.Problem == RecipeBookProblem.NotFound)
            {
                // Someone else deleted it first: same result.
            }

            var recipes = snapshot.Recipes.Select(r => r.CategoryId == id ? r with { CategoryId = null, Category = "", CategoryIcon = "" } : r);
            return (deleted, await WithFreshLookupsAsync(snapshot with { Recipes = Sorted(recipes) }, cancellationToken));
        });

    // ------------------------------------------------------------------ inspiration (Mambeno)

    public async Task<IReadOnlyList<MambenoCategory>> GetInspirationCategoriesAsync(CancellationToken cancellationToken = default) =>
        (await InspireAsync((client, token) => client.GetAllCategoriesAsync(new GetAllCategoriesRequestDto(), token), cancellationToken)).ToCategories();

    public async Task<MambenoRecipePage> SearchInspirationAsync(MambenoQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var request = query.ToRequest();
        return (await InspireAsync((client, token) => client.SearchRecipesAsync(request, token), cancellationToken)).ToPage();
    }

    public RecipeDto? FindInBook(MambenoRecipe recipe) => Inspiration.FindInBook(recipe, snapshot.Recipes);

    public async Task<RecipeDto> CopyInspirationAsync(MambenoRecipe recipe, DinnerCourse course, CancellationToken cancellationToken = default)
    {
        var copy = FindInBook(recipe) ?? await CreateRecipeAsync(Inspiration.ToDraft(recipe, Categories, course), cancellationToken);
        StartPictureCopy(copy, recipe);
        return copy;
    }

    /// <summary>
    /// Gives the copy Mambeno's picture in the background, so choosing the dish never waits for it. The recipe book only takes a
    /// file, so the picture is downloaded and uploaded. A copy that has a photo keeps it: the family's own photo always wins.
    /// </summary>
    private void StartPictureCopy(RecipeDto copy, MambenoRecipe recipe)
    {
        if (copy.HasImage || recipe.ImageUrl is not { } url || !isConfigured)
        {
            return;
        }

        lock (pictureLock)
        {
            if (!pictureCopies.ContainsKey(copy.Id))
            {
                pictureCopies[copy.Id] = Task.Run(() => CopyPictureAsync(copy.Id, recipe.Id, url));
            }
        }
    }

    /// <summary>Never throws: a picture is nice to have, so a failure is only logged, and the copy stays without one.</summary>
    private async Task CopyPictureAsync(int recipeId, int mambenoId, string url)
    {
        try
        {
            var picture = await recipeBook.DownloadImageAsync(url);
            if (MambenoImages.FileName(mambenoId, picture) is not { } fileName)
            {
                logger.LogWarning("Mambeno's picture for recipe {RecipeId} is not a jpg, png, webp or gif and was not copied", recipeId);
                return;
            }

            // The family may have added a photo or deleted the recipe while the picture was downloaded.
            if (Find(recipeId) is not { HasImage: false })
            {
                return;
            }

            using var stream = new MemoryStream(picture, writable: false);
            await SetRecipeImageAsync(recipeId, stream, fileName);
            logger.LogInformation("Copied Mambeno's picture to recipe {RecipeId} ({Bytes} bytes)", recipeId, picture.Length);
        }
        catch (RecipeBookException ex)
        {
            logger.LogWarning(ex, "Could not copy Mambeno's picture to recipe {RecipeId} ({Problem})", recipeId, ex.Problem);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not copy Mambeno's picture to recipe {RecipeId}", recipeId);
        }
        finally
        {
            lock (pictureLock)
            {
                pictureCopies.Remove(recipeId);
            }
        }
    }

    /// <summary>Completes when the pictures being copied right now are done. For tests.</summary>
    internal Task PictureCopiesAsync()
    {
        lock (pictureLock)
        {
            return Task.WhenAll(pictureCopies.Values.ToList());
        }
    }

    // ------------------------------------------------------------------ plumbing

    /// <summary>Checks both configurations again (a new key works without a restart). Returns whether the recipe book is set up.</summary>
    private async Task<bool> CheckConfigurationAsync(CancellationToken cancellationToken)
    {
        var configured = await recipeBook.IsConfiguredAsync(cancellationToken);
        var inspiration = MambenoSetup.From(configuration).IsConfigured;
        if (configured != isConfigured || inspiration != hasInspiration)
        {
            isConfigured = configured;
            hasInspiration = inspiration;
            NotifyChanged();
        }

        return configured;
    }

    /// <summary>Runs one write against the recipe book, then stores the resulting copy and tells the screens.</summary>
    private async Task<T> WriteAsync<T>(Func<Task<(T Result, RecipeBookSnapshotDto Next)>> write)
    {
        await gate.WaitAsync();
        try
        {
            var (result, next) = await write();
            await SaveAsync(next);
            NotifyChanged();
            return result;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Category counts and ingredient names change with every write. Nice to have: a failure keeps the old lookups.</summary>
    private async Task<RecipeBookSnapshotDto> WithFreshLookupsAsync(RecipeBookSnapshotDto next, CancellationToken cancellationToken)
    {
        try
        {
            return next with { Lookups = SortedLookups((await recipeBook.GetLookupsAsync(cancellationToken)).ToLookups()) };
        }
        catch (RecipeBookException ex)
        {
            logger.LogInformation(ex, "Could not refresh the recipe book's lookups after a change ({Problem})", ex.Problem);
            return next;
        }
    }

    private async Task SaveAsync(RecipeBookSnapshotDto next)
    {
        snapshot = next;
        if (next.LastSuccess is not { } last)
        {
            // Only a write so far, never a full fetch: keep it in memory, but don't let a partial copy look complete in app.db.
            return;
        }

        try
        {
            await snapshotRepository.SaveAsync(next with { LastSuccess = last.ToUniversalTime() });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The recipe book itself has the change. The copy is saved again at the next refresh.
            logger.LogWarning(ex, "Could not save the local copy of the recipe book");
        }
    }

    /// <summary>
    /// One call to Mambeno with its own timeout (Mambeno:RequestTimeoutSeconds). The client's failures become a
    /// <see cref="MambenoException"/> with a Danish message (<see cref="MambenoErrors"/>) and are logged once, here.
    /// </summary>
    private async Task<T> InspireAsync<T>(Func<IMambeno, CancellationToken, Task<T>> call, CancellationToken cancellationToken)
    {
        var setup = MambenoSetup.From(configuration);
        if (!setup.IsConfigured)
        {
            var notConfigured = MambenoErrors.NotConfigured();
            LogInspirationFailure(notConfigured);
            throw notConfigured;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(setup.RequestTimeout);
        try
        {
            return await call(mambeno(), timeout.Token);
        }
        catch (Exception ex) when (MambenoErrors.Translate(ex, cancellationToken.IsCancellationRequested) is { } failure)
        {
            LogInspirationFailure(failure);
            throw failure;
        }
    }

    private void LogInspirationFailure(MambenoException ex) =>
        logger.Log(ex.Problem == MambenoProblem.Invalid ? LogLevel.Information : LogLevel.Warning, ex,
            "Mambeno failed ({Problem}, {StatusCode})", ex.Problem, (int?)ex.UpstreamStatusCode);

    private void SetStatus(RecipeSyncStatus next)
    {
        status = next;
        NotifyChanged();
    }

    private void NotifyChanged()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A RecipeManager.Changed handler failed");
        }
    }

    private static RecipeBookSnapshotDto WithRecipe(RecipeBookSnapshotDto current, RecipeDto recipe) =>
        current with { Recipes = Sorted(current.Recipes.Where(r => r.Id != recipe.Id).Append(recipe)) };

    private static RecipeBookSnapshotDto Without(RecipeBookSnapshotDto current, int id) =>
        current with { Recipes = [.. current.Recipes.Where(r => r.Id != id)] };

    private static IReadOnlyList<RecipeDto> Sorted(IEnumerable<RecipeDto> recipes) =>
        [.. recipes.OrderBy(r => r.Title, TitleOrder).ThenBy(r => r.Id)];

    private static RecipeLookupsDto SortedLookups(RecipeLookupsDto lookups) => lookups with
    {
        Categories = [.. lookups.Categories.OrderBy(c => c.Name, TitleOrder)],
        Units = [.. lookups.Units.Distinct(StringComparer.OrdinalIgnoreCase).Order(TitleOrder)],
        Ingredients = [.. lookups.Ingredients.OrderByDescending(i => i.RecipeCount).ThenBy(i => i.Name, TitleOrder)],
    };
}
