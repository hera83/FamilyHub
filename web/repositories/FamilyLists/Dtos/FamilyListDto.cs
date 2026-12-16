namespace web.Repositories.FamilyLists.Dtos;

/// <summary>
/// A whole list with its sections and items in order. Read and saved as a whole by the repository; the PIN code's hash is
/// never part of it (only <see cref="IsLocked"/>), so it cannot end up on a screen.
/// </summary>
public sealed record FamilyListDto
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public string Name { get; init; } = string.Empty;

    /// <summary>The day the list is for. Null = no date.</summary>
    public DateOnly? Date { get; init; }

    /// <summary>The list has a PIN code. Read only: the code is set with the repository's <c>SetPinHashAsync</c>.</summary>
    public bool IsLocked { get; init; }

    /// <summary>When it was archived (UTC). Null = active.</summary>
    public DateTime? ArchivedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public IReadOnlyList<ListSectionDto> Sections { get; init; } = [];
}
