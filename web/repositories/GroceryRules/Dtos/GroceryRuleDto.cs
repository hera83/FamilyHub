using web.Data.Models;

namespace web.Repositories.GroceryRules.Dtos;

/// <summary>
/// How the family buys a grocery: staple or not, whole packs or the total, and where it is in the shop. The catalogue gives a
/// default (<c>ShoppingCalculator.DefaultRule</c>), and the family's own rule replaces it.
/// </summary>
public sealed record GroceryRuleDto
{
    /// <summary>The grocery's key (<c>GroceryIdentity.Key</c>), e.g. "mælk".</summary>
    public required string Key { get; init; }

    /// <summary>The family always has it. It only goes on the list when they mark it as missing.</summary>
    public bool IsStaple { get; init; }

    public BuyMode Mode { get; init; }

    /// <summary>What <see cref="PackSizes"/> are measured in.</summary>
    public Measure? PackMeasure { get; init; }

    /// <summary>The pack sizes in base units (ml, g, stk), largest first.</summary>
    public IReadOnlyList<double> PackSizes { get; init; } = [];

    public GrocerySection Section { get; init; } = GrocerySection.Other;
}
