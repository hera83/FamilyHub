using web.Data.Models;
using web.Repositories.GroceryRules.Dtos;

namespace web.Managers.ShoppingLists.Dtos;

/// <summary>One line on the shopping list: a grocery with everything the week needs of it added up.</summary>
public sealed record ShoppingLine
{
    /// <summary>The grocery's key – what rules and marks are stored by.</summary>
    public required string Key { get; init; }

    /// <summary>"Mælk".</summary>
    public required string Name { get; init; }

    /// <summary>What to buy: "2 l", "2 × 250 g", "800 g + 500 g", "1,3 kg", "3 dåser". Empty when no amount is known.</summary>
    public string Amount { get; init; } = "";

    /// <summary>What the week needs, when that is not what is bought (packs): "1,3 l". Otherwise null.</summary>
    public string? Need { get; init; }

    /// <summary>Where it comes from: the dishes and "Fast vare", in the week's order.</summary>
    public IReadOnlyList<string> Sources { get; init; } = [];

    /// <summary>How it is bought – the family's rule or the catalogue's.</summary>
    public required GroceryRuleDto Rule { get; init; }

    /// <summary>The family has changed how this grocery is bought (<see cref="Rule"/> is theirs).</summary>
    public bool HasOwnRule { get; init; }

    /// <summary>What the dishes need in the main measure (for the rule editor's preview). Null when no amount is known.</summary>
    public Measured? Total { get; init; }

    /// <summary>A staple used by the week's dishes (and not a fixed item).</summary>
    public bool IsStaple { get; init; }

    /// <summary>A staple marked as missing this week – it is on the list.</summary>
    public bool IsNeeded { get; init; }

    /// <summary>Crossed out this week.</summary>
    public bool IsDone { get; init; }

    public GrocerySection Section => Rule.Section;

    /// <summary>On the list to buy (staples only when marked as missing).</summary>
    public bool IsOnList => !IsStaple || IsNeeded;
}
