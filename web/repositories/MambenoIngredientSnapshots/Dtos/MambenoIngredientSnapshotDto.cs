namespace web.Repositories.MambenoIngredientSnapshots.Dtos;

/// <summary>The local copy of Mambeno's ingredient list.</summary>
public sealed record MambenoIngredientSnapshotDto
{
    /// <summary>When the list was fetched (UTC).</summary>
    public DateTimeOffset FetchedAt { get; init; }

    /// <summary>Every ingredient, by Mambeno's id.</summary>
    public IReadOnlyList<MambenoIngredientDto> Ingredients { get; init; } = [];
}
