namespace web.Repositories.RecipeBookSnapshots.Dtos;

/// <summary>One ingredient line, e.g. "2 dl mælk".</summary>
public sealed record RecipeIngredientDto
{
    /// <summary>The amount exactly as written ("2", "1½", "2-3", "1,5"). May be empty.</summary>
    public string Amount { get; init; } = string.Empty;

    /// <summary>The amount as a number when it can be read ("1½" → 1.5), otherwise null. Used for scaling and shopping lists.</summary>
    public double? Quantity { get; init; }

    public string Unit { get; init; } = string.Empty;

    public required string Name { get; init; }
}
