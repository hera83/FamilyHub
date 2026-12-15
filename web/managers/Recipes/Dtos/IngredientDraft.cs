namespace web.Managers.Recipes.Dtos;

/// <summary>One ingredient line in a <see cref="RecipeDraft"/>.</summary>
public sealed record IngredientDraft
{
    public const int MaxAmountLength = 50;
    public const int MaxUnitLength = 50;
    public const int MaxNameLength = 200;

    /// <summary>Free text: "2", "1½", "2-3". The recipe book works out the quantity itself.</summary>
    public string? Amount { get; init; }

    public string? Unit { get; init; }

    public required string Name { get; init; }
}
