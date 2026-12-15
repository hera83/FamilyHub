namespace web.Managers.Recipes.Dtos;

/// <summary>An ingredient line adjusted to a number of people, ready to show ("1½ dl mælk").</summary>
public sealed record ScaledIngredient
{
    public required string Name { get; init; }

    public string Unit { get; init; } = "";

    /// <summary>Scaled quantity, or null when the amount is not a number ("2-3", "en knivspids").</summary>
    public double? Quantity { get; init; }

    /// <summary>What to show: the scaled number in Danish ("1½", "0,3", "250"), or the original text when it cannot be scaled.</summary>
    public string AmountText { get; init; } = "";

    public bool IsHeading { get; init; }

    /// <summary>"1½ dl mælk": the whole line.</summary>
    public string Text => string.Join(' ', new[] { AmountText, Unit, Name }.Where(p => p.Length > 0));
}
