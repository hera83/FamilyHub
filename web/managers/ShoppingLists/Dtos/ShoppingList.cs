using web.Managers.ShoppingLists.Rules;
using web.Repositories.Dinners.Dtos;
using web.Repositories.FixedItems.Dtos;

namespace web.Managers.ShoppingLists.Dtos;

/// <summary>The week's shopping list.</summary>
public sealed record ShoppingList
{
    public static ShoppingList Empty { get; } = new();

    /// <summary>The Monday of the week.</summary>
    public DateOnly Week { get; init; }

    /// <summary>The first day whose dishes are included (Monday, or today when the rest of this week is shown).</summary>
    public DateOnly From { get; init; }

    /// <summary>
    /// How many people the amounts are for (the family's number), except the days in <see cref="OtherServings"/>. 0 = each recipe's
    /// own number.
    /// </summary>
    public int Servings { get; init; }

    /// <summary>The days with dishes on the list whose dinner is for another number of people than <see cref="Servings"/>, by date.</summary>
    public IReadOnlyList<DinnerServings> OtherServings { get; init; } = [];

    /// <summary>What to buy, in the shop's order (<see cref="GrocerySections.ShopOrder"/>), then A–Å.</summary>
    public IReadOnlyList<ShoppingLine> Lines { get; init; } = [];

    /// <summary>The staples the dishes use, A–Å – on the list (<see cref="ShoppingLine.IsNeeded"/>) or not.</summary>
    public IReadOnlyList<ShoppingLine> Staples { get; init; } = [];

    /// <summary>The fixed items on this week's list: every week's and this week's own.</summary>
    public IReadOnlyList<FixedItemDto> FixedItems { get; init; } = [];

    /// <summary>The dishes from the recipe book whose ingredients are on the list, in the week's order.</summary>
    public IReadOnlyList<DinnerDto> Dishes { get; init; } = [];

    /// <summary>
    /// Dishes from the recipe book without a number of people: their amounts are the recipe's own, as they could not be worked out
    /// for <see cref="Servings"/> (or the day's number). Also in <see cref="Dishes"/>.
    /// </summary>
    public IReadOnlyList<DinnerDto> NotScaled { get; init; } = [];

    /// <summary>Dishes without ingredients: the family's own ("Rester") and recipes no longer in the book.</summary>
    public IReadOnlyList<DinnerDto> WithoutIngredients { get; init; } = [];

    /// <summary>
    /// The days' extras (vegetables to nibble on) whose groceries are on the list without amounts, from "Ekstra", in the week's order.
    /// Not in <see cref="Dishes"/> or <see cref="WithoutIngredients"/>.
    /// </summary>
    public IReadOnlyList<DinnerDto> Extras { get; init; } = [];

    /// <summary>Lines not crossed out.</summary>
    public int Remaining => Lines.Count(l => !l.IsDone);
}
