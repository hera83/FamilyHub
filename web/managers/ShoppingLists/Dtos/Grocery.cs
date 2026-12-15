using web.Data.Models;
using web.Managers.ShoppingLists.Rules;

namespace web.Managers.ShoppingLists.Dtos;

/// <summary>What the hub knows about a grocery out of the box: where it is in the shop and how it is sold.</summary>
public sealed record Grocery
{
    /// <summary>The name on the shopping list, e.g. "Mælk".</summary>
    public required string Name { get; init; }

    public GrocerySection Section { get; init; } = GrocerySection.Other;

    /// <summary>Other names in recipes, lower case: "sødmælk", "letmælk" …</summary>
    public IReadOnlyList<string> Aliases { get; init; } = [];

    /// <summary>What the pack sizes are measured in. Null = no packs (the total goes on the list).</summary>
    public Measure? PackMeasure { get; init; }

    /// <summary>The pack sizes in the shop, in base units (ml, g, stk). Empty = the total goes on the list.</summary>
    public IReadOnlyList<double> PackSizes { get; init; } = [];

    /// <summary>Grams in one dl – so "4 dl havregryn" and "200 g havregryn" can be added up.</summary>
    public double? GramsPerDl { get; init; }

    /// <summary>The family always has it (salt, pepper, oil) – it only goes on the list when they say it's missing.</summary>
    public bool IsStaple { get; init; }

    /// <summary>Never bought (tap water).</summary>
    public bool IsFree { get; init; }

    /// <summary>Units only this grocery has: "fed" hvidløg = 0,1 stk, "terning" gær = 50 g.</summary>
    public IReadOnlyDictionary<string, Measured> Units { get; init; } = new Dictionary<string, Measured>();

    /// <summary>The key the grocery is recognised and stored by: the name in lower case.</summary>
    public string Key => GroceryCatalog.Clean(Name);
}
