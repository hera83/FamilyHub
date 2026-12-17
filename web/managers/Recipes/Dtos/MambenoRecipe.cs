namespace web.Managers.Recipes.Dtos;

/// <summary>A recipe from Mambeno – read only.</summary>
public sealed record MambenoRecipe
{
    public required int Id { get; init; }

    public required string Title { get; init; }

    /// <summary>Mambeno's introduction to the dish. May be empty.</summary>
    public string Description { get; init; } = "";

    /// <summary>The main category's id, or <c>null</c> when the recipe has none.</summary>
    public int? CategoryId { get; init; }

    /// <summary>The main category's name. Empty = none.</summary>
    public string Category { get; init; } = "";

    /// <summary>Every category the recipe is in – often several ("Aftensmad", "Fisk", …).</summary>
    public IReadOnlyList<MambenoCategoryRef> Categories { get; init; } = [];

    public int PrepTimeMinutes { get; init; }

    public int CookTimeMinutes { get; init; }

    /// <summary>Kitchen time + waiting time. 0 = unknown, not "fast".</summary>
    public int TotalTimeMinutes { get; init; }

    /// <summary>Persons the amounts are for. 0 = unknown.</summary>
    public int Servings { get; init; }

    public string Author { get; init; } = "";

    /// <summary>Tips, often a job for the children. May be empty.</summary>
    public string Notes { get; init; } = "";

    /// <summary>When Mambeno last changed the recipe (UTC).</summary>
    public DateTimeOffset LastModified { get; init; }

    /// <summary>
    /// The public, absolute address of Mambeno's picture of the dish (on mambeno.dk, no key), or <c>null</c> when Mambeno has none:
    /// its default image ("Billede ikke fundet") is left out (<c>MambenoImages.Picture</c>).
    /// </summary>
    public string? ImageUrl { get; init; }

    /// <summary>The recipe on mambeno.dk.</summary>
    public string? SourceUrl { get; init; }

    public IReadOnlyList<MambenoIngredient> Ingredients { get; init; } = [];

    public IReadOnlyList<string> Steps { get; init; } = [];

    public bool HasTime => TotalTimeMinutes > 0;

    public bool CanScale => Servings > 0;

    public bool HasImage => !string.IsNullOrWhiteSpace(ImageUrl);
}
