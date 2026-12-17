namespace web.Repositories.MambenoIngredientSnapshots.Dtos;

/// <summary>One ingredient in Mambeno's ingredient list: its name and whether it is a staple ("salt", "olivenolie").</summary>
public sealed record MambenoIngredientDto
{
    /// <summary>Mambeno's id for the ingredient.</summary>
    public int Id { get; init; }

    /// <summary>The name as Mambeno writes it ("hvidløg", "grillost - også kaldet halloumi").</summary>
    public required string Name { get; init; }

    /// <summary>A staple the family usually has – registered in Mambeno.</summary>
    public bool IsStaple { get; init; }
}
