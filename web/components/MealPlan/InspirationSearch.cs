using web.Data.Models;
using web.Managers.Recipes.Dtos;
using web.Managers.Recipes.Interfaces;
using web.Managers.Recipes.Rules;

namespace web.Components.MealPlan;

/// <summary>
/// The Mambeno part of the recipe picker's list: Mambeno's ~4,800 recipes, searched a moment after the last key, 30 at
/// a time ("Vis flere"), as Mambeno has them: the app works the amounts out for the family itself (<c>RecipeMath.ForServings</c>),
/// because Mambeno sends its default image instead of the dish's picture for a recipe it has worked out for another number of
/// people. Without a search it starts on the course's own category ("Aftensmad", "Kager, bagværk og sødt"). A newer search cancels an older one, and the same search is not
/// fetched again when the picker renders. No rendering of its own: <see cref="RecipePickerDialog"/> shows the recipes
/// under the recipe book's, in the same list. Used from the picker's render thread only.
/// </summary>
public sealed class InspirationSearch(IRecipeManager recipes) : IDisposable
{
    public const int PageSize = 30;

    /// <summary>How long to wait after the last key before searching – one call per word, not per letter.</summary>
    internal static TimeSpan SearchDelay { get; set; } = TimeSpan.FromMilliseconds(400);

    private readonly List<MambenoRecipe> items = [];
    private IReadOnlyList<MambenoCategory> categories = [];
    private bool categoriesLoaded;
    private Request? current;
    private int? currentCategoryId;
    private CancellationTokenSource? pending;
    private int version;
    private int page;
    private int totalPages;
    private int totalCount;

    /// <summary>The recipes found so far (empty while a new search runs).</summary>
    public IReadOnlyList<MambenoRecipe> Items => items;

    public bool Loading { get; private set; }

    /// <summary>Why the last search failed, or null.</summary>
    public MambenoException? Error { get; private set; }

    /// <summary>Mambeno has more recipes for the search than <see cref="Items"/>.</summary>
    public bool HasMore => !Loading && Error is null && page < totalPages;

    /// <summary>How many recipes are left after <see cref="Items"/>.</summary>
    public int Remaining => Math.Max(0, totalCount - items.Count);

    /// <summary>Mambeno's recipes for the search – unless they are already shown (or being fetched).</summary>
    /// <param name="delay">The family is typing: wait <see cref="SearchDelay"/> first.</param>
    public Task SearchAsync(string search, DinnerCourse course, bool delay)
    {
        var request = new Request(search.Trim(), course);
        return request == current ? Task.CompletedTask : LoadAsync(request, delay);
    }

    /// <summary>Nothing from Mambeno (the picker is closed, or one of the book's categories is chosen). A pending search stops.</summary>
    public void Clear()
    {
        Cancel();
        version++;
        current = null;
        currentCategoryId = null;
        items.Clear();
        page = totalPages = totalCount = 0;
        Loading = false;
        Error = null;
    }

    /// <summary>"Prøv igen" after an error: the same search once more – and the categories, if they could not be fetched.</summary>
    public Task RetryAsync() => current is { } request ? LoadAsync(request, delay: false) : Task.CompletedTask;

    /// <summary>"Vis flere": the next 30. Called by a HubButton, which shows busy and the error toast if it fails.</summary>
    public async Task MoreAsync()
    {
        if (current is not { } request || !HasMore)
        {
            return;
        }

        var mine = version;
        var result = await recipes.SearchInspirationAsync(Query(request, currentCategoryId, page + 1));
        if (mine != version)
        {
            return;
        }

        var known = items.Select(r => r.Id).ToHashSet();
        items.AddRange(result.Items.Where(r => known.Add(r.Id)));
        page = result.Page;
        totalPages = result.TotalPages;
        totalCount = result.TotalCount;
    }

    public void Dispose() => Cancel();

    private async Task LoadAsync(Request request, bool delay)
    {
        Cancel();
        pending = new CancellationTokenSource();
        var token = pending.Token;
        var mine = ++version;
        current = request;
        items.Clear();
        page = totalPages = totalCount = 0;
        Loading = true;
        Error = null;

        try
        {
            if (delay && SearchDelay > TimeSpan.Zero)
            {
                await Task.Delay(SearchDelay, token);
            }

            // The course's category is only a starting point: a search looks in all of Mambeno.
            var categoryId = request.Search.Length == 0 ? Inspiration.CategoryFor(request.Course, await CategoriesAsync(token)) : null;
            var result = await recipes.SearchInspirationAsync(Query(request, categoryId, 1), token);
            if (mine != version)
            {
                return;
            }

            currentCategoryId = categoryId;
            items.AddRange(result.Items);
            page = result.Page;
            totalPages = result.TotalPages;
            totalCount = result.TotalCount;
        }
        catch (OperationCanceledException)
        {
            // A newer search (or Clear) took over.
        }
        catch (MambenoException ex)
        {
            if (mine == version)
            {
                Error = ex;
            }
        }
        finally
        {
            if (mine == version)
            {
                Loading = false;
            }
        }
    }

    // Fetched once; without them the search still works (it just doesn't start on the course's category). The manager logs it.
    private async Task<IReadOnlyList<MambenoCategory>> CategoriesAsync(CancellationToken cancellationToken)
    {
        if (!categoriesLoaded)
        {
            try
            {
                categories = await recipes.GetInspirationCategoriesAsync(cancellationToken);
                categoriesLoaded = true;
            }
            catch (MambenoException)
            {
            }
        }

        return categories;
    }

    private static MambenoQuery Query(Request request, int? categoryId, int pageNumber) => new()
    {
        Search = request.Search,
        CategoryId = categoryId,
        Page = pageNumber,
        PageSize = PageSize,
    };

    private void Cancel()
    {
        pending?.Cancel();
        pending?.Dispose();
        pending = null;
    }

    private sealed record Request(string Search, DinnerCourse Course);
}
