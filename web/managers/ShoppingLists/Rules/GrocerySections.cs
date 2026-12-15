using web.Data.Models;

namespace web.Managers.ShoppingLists.Rules;

public static class GrocerySections
{
    /// <summary>The order of a Danish supermarket: fruit and vegetables first, household last.</summary>
    public static IReadOnlyList<GrocerySection> ShopOrder { get; } =
    [
        GrocerySection.Produce, GrocerySection.Bakery, GrocerySection.MeatAndFish, GrocerySection.Chilled,
        GrocerySection.Pantry, GrocerySection.Frozen, GrocerySection.Drinks, GrocerySection.Household, GrocerySection.Other,
    ];

    public static string Label(this GrocerySection section) => section switch
    {
        GrocerySection.Produce => "Frugt og grønt",
        GrocerySection.Bakery => "Brød",
        GrocerySection.MeatAndFish => "Kød og fisk",
        GrocerySection.Chilled => "Mejeri og køl",
        GrocerySection.Pantry => "Kolonial",
        GrocerySection.Frozen => "Frost",
        GrocerySection.Drinks => "Drikkevarer",
        GrocerySection.Household => "Husholdning",
        _ => "Andet",
    };

    /// <summary>Position in <see cref="ShopOrder"/>, for sorting.</summary>
    public static int Position(this GrocerySection section)
    {
        for (var i = 0; i < ShopOrder.Count; i++)
        {
            if (ShopOrder[i] == section)
            {
                return i;
            }
        }

        return ShopOrder.Count;
    }
}
