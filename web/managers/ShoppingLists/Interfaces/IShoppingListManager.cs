using web.Data.Models;
using web.Managers.ShoppingLists.Dtos;
using web.Repositories.FixedItems.Dtos;
using web.Repositories.GroceryRules.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.ShoppingLists.Interfaces;

public interface IShoppingListManager
{
    /// <summary>
    /// Raised after fixed items, rules or marks changed, and after every fetch of Mambeno's ingredient list (the staples may have
    /// changed). May come from any thread – use <c>InvokeAsync</c>.
    /// </summary>
    event Action? Changed;

    /// <summary>Where the staples come from: the copy of Mambeno's ingredient list and how fresh it is (Madplan-indstillinger).</summary>
    StapleSyncStatus StapleStatus { get; }

    /// <summary>Reads the copy of Mambeno's ingredient list from app.db. Called once at start-up (Program.cs).</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches Mambeno's whole ingredient list (every page) and saves the copy when it changed. False when Mambeno is not set up or
    /// the fetch failed: the copy is kept, <see cref="StapleStatus"/> says why, and the failure is logged once. Used by
    /// <c>IngredientSyncWorker</c> and "Hent igen".
    /// </summary>
    Task<bool> RefreshStaplesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The shopping list for the week containing <paramref name="week"/>, with the dishes from <paramref name="from"/>
    /// (a day in the week; earlier days are left out – e.g. the rest of this week). <paramref name="recipes"/> is the recipe
    /// book (<c>IRecipeManager.Recipes</c>): planned recipes not in it are dishes without ingredients. A recipe from Mambeno comes with
    /// its dish (<c>DinnerDto.MambenoRecipe</c>). The amounts are for the
    /// number of people the family cooks for (<c>IMealPlanManager.Servings</c>, read from app.db). The list does not change by itself
    /// when that number changes: <c>IMealPlanManager.Changed</c> says so. Staples follow Mambeno's ingredient list (<see cref="StapleStatus"/>),
    /// and the catalogue until it has been fetched.
    /// </summary>
    Task<ShoppingList> GetAsync(DateOnly week, DateOnly from, IEnumerable<RecipeDto> recipes, CancellationToken cancellationToken = default);

    /// <summary>Adds a fixed item. Throws <see cref="ArgumentException"/> without a name.</summary>
    Task<FixedItemDto> AddItemAsync(FixedItemDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Changes a fixed item. Null when it no longer exists (removed on another screen).</summary>
    Task<FixedItemDto?> UpdateItemAsync(Guid id, FixedItemDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Removes a fixed item right away and returns it, for "Fortryd" via <see cref="RestoreItemAsync"/>.</summary>
    Task<FixedItemDto?> RemoveItemAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>"Fortryd": puts a removed fixed item back (with a new id).</summary>
    Task<FixedItemDto> RestoreItemAsync(FixedItemDto item, CancellationToken cancellationToken = default);

    /// <summary>Saves how the family buys a grocery – it replaces the catalogue's way. Throws <see cref="ArgumentException"/> without a key.</summary>
    Task SetRuleAsync(GroceryRuleDto rule, CancellationToken cancellationToken = default);

    /// <summary>"Brug standard": forgets the family's own rule, so the catalogue's is used again.</summary>
    Task ResetRuleAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crosses a grocery out (<see cref="ShoppingMarkFlags.Done"/>) or marks a staple as missing (<see cref="ShoppingMarkFlags.Needed"/>)
    /// in the week containing <paramref name="week"/> – or undoes it.
    /// </summary>
    Task SetMarkAsync(DateOnly week, string key, ShoppingMarkFlags mark, bool on, CancellationToken cancellationToken = default);
}
