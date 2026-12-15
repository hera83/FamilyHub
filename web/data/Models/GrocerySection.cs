namespace web.Data.Models;

/// <summary>Where in the shop a grocery is. The shopping list is grouped this way. Stored as text. The numbers are the old madplan.db's.</summary>
public enum GrocerySection
{
    Produce = 1,
    Bakery = 2,
    MeatAndFish = 3,
    Chilled = 4,
    Pantry = 5,
    Frozen = 6,
    Drinks = 7,
    Household = 8,
    Other = 9,
}
