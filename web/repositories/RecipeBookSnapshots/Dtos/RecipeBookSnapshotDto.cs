namespace web.Repositories.RecipeBookSnapshots.Dtos;

/// <summary>The local copy of the recipe book: every recipe and the lookups. Same format as the old <c>madplan/opskrifter.json</c>.</summary>
public sealed record RecipeBookSnapshotDto
{
    public static RecipeBookSnapshotDto Empty { get; } = new();

    /// <summary>Every recipe, A–Å.</summary>
    public IReadOnlyList<RecipeDto> Recipes { get; init; } = [];

    public RecipeLookupsDto Lookups { get; init; } = RecipeLookupsDto.Empty;

    /// <summary>When the whole book was last fetched (UTC). Null = never.</summary>
    public DateTimeOffset? LastSuccess { get; init; }
}
