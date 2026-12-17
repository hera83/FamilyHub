using System.Net;
using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Time;
using web.Managers.MealPlans.Rules;
using web.Managers.Recipes.Dtos;
using web.Managers.Recipes.Rules;
using web.Managers.ShoppingLists.Dtos;
using web.Managers.ShoppingLists.Interfaces;
using web.Managers.ShoppingLists.Rules;
using web.Repositories.Dinners.Interfaces;
using web.Repositories.FixedItems.Dtos;
using web.Repositories.FixedItems.Interfaces;
using web.Repositories.GroceryRules.Dtos;
using web.Repositories.GroceryRules.Interfaces;
using web.Repositories.MambenoIngredientSnapshots.Dtos;
using web.Repositories.MambenoIngredientSnapshots.Interfaces;
using web.Repositories.MealPlanPreferences.Interfaces;
using web.Repositories.RecipeBookSnapshots.Dtos;
using web.Repositories.ShoppingMarks.Interfaces;
using web.Services.Mambeno.Dtos;
using web.Services.Mambeno.Interface;

namespace web.Managers.ShoppingLists;

/// <summary>
/// The family's shopping list: works it out for a week from the meal plan and the recipe book
/// (<see cref="ShoppingCalculator"/>) and keeps what the family adds to it – fixed items, their own way of buying a grocery
/// and the week's marks. Which groceries are staples comes from Mambeno's ingredient list: a copy is kept in app.db and fetched
/// again by <c>IngredientSyncWorker</c> (<see cref="StapleRules"/>). Shared by every screen (singleton): <see cref="Changed"/>
/// tells the others when something is added, changed or crossed out, or the staples were fetched.
/// </summary>
/// <param name="mambeno">
/// Creates the Mambeno client for one fetch. The client needs a valid address when it is created, and Mambeno may be without one,
/// so it is only created once <see cref="MambenoSetup"/> says it is set up (Program.cs).
/// </param>
public sealed class ShoppingListManager(
    IDinnerRepository dinnerRepository,
    IFixedItemRepository fixedItemRepository,
    IGroceryRuleRepository groceryRuleRepository,
    IShoppingMarkRepository shoppingMarkRepository,
    IMealPlanPreferenceRepository mealPlanPreferenceRepository,
    IMambenoIngredientSnapshotRepository ingredientSnapshotRepository,
    Func<IMambeno> mambeno,
    IConfiguration configuration,
    IHubClock clock,
    ILogger<ShoppingListManager> logger) : IShoppingListManager
{
    /// <summary>Marks and one-week items are kept this many weeks after their week, then cleared away.</summary>
    internal const int KeepWeeks = 8;

    /// <summary>Mambeno's ingredient list is fetched this many at a time – the API's largest page.</summary>
    internal const int IngredientPageSize = 500;

    /// <summary>A stop if the API keeps sending full pages: 50 × 500 = 25.000 ingredients (there are about 1.800).</summary>
    internal const int MaxIngredientPages = 50;

    // One writer at a time: a mark is read, changed and written, so two screens never undo each other's tap.
    private readonly SemaphoreSlim gate = new(1, 1);

    // One fetch of Mambeno's ingredient list at a time (the worker and "Hent igen").
    private readonly SemaphoreSlim stapleGate = new(1, 1);

    private volatile StapleList staples = StapleList.None;
    private volatile StapleSyncStatus stapleStatus = StapleSyncStatus.Never;

    public event Action? Changed;

    public StapleSyncStatus StapleStatus => stapleStatus;

    public async Task<ShoppingList> GetAsync(DateOnly week, DateOnly from, IEnumerable<RecipeDto> recipes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipes);
        var monday = MealPlanRules.WeekStart(week);
        var first = from < monday ? monday : from;
        var book = recipes.DistinctBy(r => r.Id).ToDictionary(r => r.Id);

        var dishes = await dinnerRepository.GetRangeAsync(first, monday.AddDays(7), cancellationToken);
        var items = await fixedItemRepository.GetForWeekAsync(monday, cancellationToken);
        var rules = await groceryRuleRepository.GetAllAsync(cancellationToken);
        var marks = await shoppingMarkRepository.GetForWeekAsync(monday, cancellationToken);

        // The number the family cooks for belongs to the meal plan (MealPlanManager saves it); read here like the dishes.
        var preference = await mealPlanPreferenceRepository.GetAsync(cancellationToken);

        return ShoppingCalculator.Build(new ShoppingInput
        {
            Week = monday,
            From = first,
            Servings = MealPlanRules.ClampServings(preference?.Servings ?? 0),
            // A recipe from Mambeno comes with its dish; the book's recipes are looked up.
            Dishes = [.. dishes.Select(d => (d, d.RecipeFrom(id => book.GetValueOrDefault(id))))],
            FixedItems = items,
            Rules = rules.ToDictionary(r => r.Key, StringComparer.Ordinal),
            Marks = marks.ToDictionary(m => m.Key, m => m.Marks, StringComparer.Ordinal),
            StapleIndex = staples.Index,
        });
    }

    // ------------------------------------------------------------------ staples (Mambeno's ingredient list)

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        MambenoIngredientSnapshotDto? snapshot;
        try
        {
            snapshot = await ingredientSnapshotRepository.GetAsync(cancellationToken);
        }
        catch (JsonException ex)
        {
            // Only a copy: the catalogue decides until the worker has fetched the list again (it saves a new copy then).
            logger.LogWarning(ex, "The local copy of Mambeno's ingredient list could not be read and is fetched again");
            return;
        }

        if (snapshot is not { Ingredients.Count: > 0 })
        {
            return;
        }

        var list = StapleList.From(snapshot.Ingredients);
        staples = list;
        stapleStatus = stapleStatus with
        {
            Ingredients = list.Ingredients.Count,
            Staples = list.StapleCount,
            LastSuccess = stapleStatus.LastSuccess ?? TimeZoneInfo.ConvertTime(snapshot.FetchedAt, clock.TimeZone),
        };
        NotifyChanged();
    }

    public async Task<bool> RefreshStaplesAsync(CancellationToken cancellationToken = default)
    {
        await stapleGate.WaitAsync(cancellationToken);
        try
        {
            var attempt = clock.Now;
            var setup = MambenoSetup.From(configuration);
            if (!setup.IsConfigured)
            {
                Fail(MambenoErrors.NotConfigured(), attempt);
                return false;
            }

            List<MambenoIngredientDto> fetched;
            try
            {
                fetched = await FetchIngredientsAsync(setup, cancellationToken);
            }
            catch (Exception ex) when (MambenoErrors.Translate(ex, cancellationToken.IsCancellationRequested) is { } failure)
            {
                Fail(failure, attempt);
                return false;
            }

            // An empty list would make every staple a grocery to buy – keep the copy instead.
            if (fetched.Count == 0)
            {
                Fail(new MambenoException(HttpStatusCode.BadGateway, MambenoProblem.Failed, "Mambeno sendte en tom ingrediensliste."), attempt);
                return false;
            }

            var list = staples;
            if (!fetched.SequenceEqual(list.Ingredients))
            {
                await ingredientSnapshotRepository.SaveAsync(
                    new MambenoIngredientSnapshotDto { FetchedAt = attempt.ToUniversalTime(), Ingredients = fetched }, cancellationToken);
                list = StapleList.From(fetched);
                staples = list;
                logger.LogInformation("Mambeno's ingredient list changed: {Ingredients} ingredients, {Staples} staples",
                    list.Ingredients.Count, list.StapleCount);
            }

            if (stapleStatus.Problem is { } problem and not MambenoProblem.NotConfigured)
            {
                logger.LogInformation("Mambeno's ingredient list could be fetched again after {Problem}", problem);
            }

            stapleStatus = new StapleSyncStatus
            {
                Ingredients = list.Ingredients.Count,
                Staples = list.StapleCount,
                LastSuccess = attempt,
                LastAttempt = attempt,
            };
        }
        finally
        {
            stapleGate.Release();
        }

        NotifyChanged();
        return true;
    }

    /// <summary>Every page of the ingredient list, each call with its own timeout (Mambeno:RequestTimeoutSeconds). Sorted by id.</summary>
    private async Task<List<MambenoIngredientDto>> FetchIngredientsAsync(MambenoSetup setup, CancellationToken cancellationToken)
    {
        var client = mambeno();
        var ingredients = new List<MambenoIngredientDto>();
        for (var page = 1; page <= MaxIngredientPages; page++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(setup.RequestTimeout);
            var response = await client.SearchIngredientsAsync(
                new SearchIngredientsRequestDto { Page = page, PageSize = IngredientPageSize }, timeout.Token);
            var items = response.Items ?? [];
            ingredients.AddRange(items
                .Where(i => i.Id is not null && !string.IsNullOrWhiteSpace(i.Name))
                .Select(i => new MambenoIngredientDto { Id = i.Id!.Value, Name = i.Name!.Trim(), IsStaple = i.IsStaple == true }));

            if (items.Count < IngredientPageSize || (response.TotalCount is { } total && page * IngredientPageSize >= total))
            {
                break;
            }
        }

        return [.. ingredients.DistinctBy(i => i.Id).OrderBy(i => i.Id)];
    }

    /// <summary>A failed fetch keeps the copy. Logged when the problem is new, not every quarter of an hour.</summary>
    private void Fail(MambenoException failure, DateTimeOffset attempt)
    {
        if (stapleStatus.Problem != failure.Problem)
        {
            logger.Log(failure.Problem == MambenoProblem.NotConfigured ? LogLevel.Information : LogLevel.Warning, failure,
                "Mambeno's ingredient list failed ({Problem}, {StatusCode})", failure.Problem, (int?)failure.UpstreamStatusCode);
        }

        stapleStatus = stapleStatus with { LastAttempt = attempt, Problem = failure.Problem, ProblemMessage = failure.Message };
        NotifyChanged();
    }

    // ------------------------------------------------------------------ fixed items

    public async Task<FixedItemDto> AddItemAsync(FixedItemDraft draft, CancellationToken cancellationToken = default)
    {
        var clean = draft.Normalized();
        FixedItemDto? added = null;
        await WriteAsync(async () => added = await fixedItemRepository.CreateAsync(new CreateFixedItemDto
        {
            Name = clean.Name,
            Quantity = clean.Quantity,
            Unit = clean.Unit,
            Week = clean.Week,
        }, cancellationToken), cancellationToken);
        return added!;
    }

    public async Task<FixedItemDto?> UpdateItemAsync(Guid id, FixedItemDraft draft, CancellationToken cancellationToken = default)
    {
        var clean = draft.Normalized();
        FixedItemDto? updated = null;
        await WriteAsync(async () => updated = await fixedItemRepository.UpdateAsync(id, new UpdateFixedItemDto
        {
            Name = clean.Name,
            Quantity = clean.Quantity,
            Unit = clean.Unit,
            Week = clean.Week,
        }, cancellationToken), cancellationToken);
        return updated;
    }

    public async Task<FixedItemDto?> RemoveItemAsync(Guid id, CancellationToken cancellationToken = default)
    {
        FixedItemDto? removed = null;
        await WriteAsync(async () => removed = await fixedItemRepository.DeleteAsync(id, cancellationToken), cancellationToken);
        return removed;
    }

    public Task<FixedItemDto> RestoreItemAsync(FixedItemDto item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        return AddItemAsync(new FixedItemDraft(item.Name, item.Quantity, item.Unit, item.Week), cancellationToken);
    }

    // ------------------------------------------------------------------ rules

    public Task SetRuleAsync(GroceryRuleDto rule, CancellationToken cancellationToken = default)
    {
        var clean = rule.Normalized();
        return WriteAsync(() => groceryRuleRepository.SaveAsync(clean, cancellationToken), cancellationToken);
    }

    public Task ResetRuleAsync(string key, CancellationToken cancellationToken = default) =>
        WriteAsync(() => groceryRuleRepository.DeleteAsync(key, cancellationToken), cancellationToken);

    // ------------------------------------------------------------------ marks

    public Task SetMarkAsync(DateOnly week, string key, ShoppingMarkFlags mark, bool on, CancellationToken cancellationToken = default)
    {
        var monday = MealPlanRules.WeekStart(week);
        return WriteAsync(async () =>
        {
            var current = await shoppingMarkRepository.GetAsync(monday, key, cancellationToken);
            var marks = (current & ~mark) | (on ? mark : ShoppingMarkFlags.None);
            await shoppingMarkRepository.SetAsync(monday, key, marks, cancellationToken);
        }, cancellationToken);
    }

    // ------------------------------------------------------------------ plumbing

    private async Task WriteAsync(Func<Task> write, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            await write();

            // Marks and one-week items for weeks long gone are of no use – keep the tables small.
            var before = MealPlanRules.WeekStart(clock.Today).AddDays(-7 * KeepWeeks);
            await shoppingMarkRepository.DeleteWeeksBeforeAsync(before, cancellationToken);
            await fixedItemRepository.DeleteWeeksBeforeAsync(before, cancellationToken);
        }
        finally
        {
            gate.Release();
        }

        NotifyChanged();
    }

    /// <summary>The copy of Mambeno's ingredient list and its index by name, swapped as one.</summary>
    private sealed record StapleList(IReadOnlyList<MambenoIngredientDto> Ingredients, IReadOnlyDictionary<string, bool>? Index, int StapleCount)
    {
        public static StapleList None { get; } = new([], null, 0);

        public static StapleList From(IReadOnlyList<MambenoIngredientDto> ingredients) =>
            new(ingredients, StapleRules.Index(ingredients), ingredients.Count(i => i.IsStaple));
    }

    private void NotifyChanged()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A ShoppingListManager.Changed handler failed");
        }
    }
}
