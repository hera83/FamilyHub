namespace web.Services.Mambeno.Dtos.Recipes;

/// <summary>One line in a recipe's ingredient list.</summary>
public sealed record IngredientResponseDto
{
    /// <summary>As written, e.g. "0.5".</summary>
    public string? Amount { get; init; }

    public double? Quantity { get; init; }

    public string? Unit { get; init; }

    public string? Name { get; init; }

    /// <summary>The part of the dish, e.g. "Dressing".</summary>
    public string? Group { get; init; }

    /// <summary>The Mambeno recipe for this ingredient.</summary>
    public int? LinkedRecipeId { get; init; }
}
