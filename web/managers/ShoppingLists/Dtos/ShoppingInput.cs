using web.Data.Models;
using web.Repositories.Dinners.Dtos;
using web.Repositories.FixedItems.Dtos;
using web.Repositories.GroceryRules.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.ShoppingLists.Dtos;

/// <summary>Everything the shopping list is made from – so it can be worked out (and tested) without a database.</summary>
public sealed record ShoppingInput
{
    /// <summary>The Monday of the week.</summary>
    public DateOnly Week { get; init; }

    /// <summary>Dishes before this day are left out (eaten already).</summary>
    public DateOnly From { get; init; }

    /// <summary>
    /// How many people the family cooks for: every recipe is worked out for it – or for its day's own number (<c>DinnerDto.Servings</c>).
    /// 0 = each recipe's own number.
    /// </summary>
    public int Servings { get; init; }

    /// <summary>The week's dishes, each with its recipe from the book (null for own dishes and deleted recipes).</summary>
    public IReadOnlyList<(DinnerDto Dish, RecipeDto? Recipe)> Dishes { get; init; } = [];

    public IReadOnlyList<FixedItemDto> FixedItems { get; init; } = [];

    /// <summary>The family's own rules by grocery key.</summary>
    public IReadOnlyDictionary<string, GroceryRuleDto> Rules { get; init; } = new Dictionary<string, GroceryRuleDto>();

    /// <summary>This week's marks by grocery key.</summary>
    public IReadOnlyDictionary<string, ShoppingMarkFlags> Marks { get; init; } = new Dictionary<string, ShoppingMarkFlags>();

    /// <summary>
    /// Mambeno's ingredients by name, true = staple (<see cref="Rules.StapleRules.Index"/>). Null = the list has not been fetched,
    /// so the catalogue says which groceries are staples.
    /// </summary>
    public IReadOnlyDictionary<string, bool>? StapleIndex { get; init; }
}
