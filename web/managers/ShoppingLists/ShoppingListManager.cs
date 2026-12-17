using web.Data.Models;
using web.Infrastructure.Time;
using web.Managers.MealPlans.Rules;
using web.Managers.ShoppingLists.Dtos;
using web.Managers.ShoppingLists.Interfaces;
using web.Managers.ShoppingLists.Rules;
using web.Repositories.Dinners.Interfaces;
using web.Repositories.FixedItems.Dtos;
using web.Repositories.FixedItems.Interfaces;
using web.Repositories.GroceryRules.Dtos;
using web.Repositories.GroceryRules.Interfaces;
using web.Repositories.MealPlanPreferences.Interfaces;
using web.Repositories.RecipeBookSnapshots.Dtos;
using web.Repositories.ShoppingMarks.Interfaces;

namespace web.Managers.ShoppingLists;

/// <summary>
/// The family's shopping list: works it out for a week from the meal plan and the recipe book
/// (<see cref="ShoppingCalculator"/>) and keeps what the family adds to it – fixed items, their own way of buying a grocery
/// and the week's marks. Shared by every screen (singleton): <see cref="Changed"/> tells the others when something is added,
/// changed or crossed out.
/// </summary>
public sealed class ShoppingListManager(
    IDinnerRepository dinnerRepository,
    IFixedItemRepository fixedItemRepository,
    IGroceryRuleRepository groceryRuleRepository,
    IShoppingMarkRepository shoppingMarkRepository,
    IMealPlanPreferenceRepository mealPlanPreferenceRepository,
    IHubClock clock,
    ILogger<ShoppingListManager> logger) : IShoppingListManager
{
    /// <summary>Marks and one-week items are kept this many weeks after their week, then cleared away.</summary>
    internal const int KeepWeeks = 8;

    // One writer at a time: a mark is read, changed and written, so two screens never undo each other's tap.
    private readonly SemaphoreSlim gate = new(1, 1);

    public event Action? Changed;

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
            Dishes = [.. dishes.Select(d => (d, d.RecipeId is { } id ? book.GetValueOrDefault(id) : null))],
            FixedItems = items,
            Rules = rules.ToDictionary(r => r.Key, StringComparer.Ordinal),
            Marks = marks.ToDictionary(m => m.Key, m => m.Marks, StringComparer.Ordinal),
        });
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
