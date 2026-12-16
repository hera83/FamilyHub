using web.Data.Models;

namespace web.Repositories.FamilyLists.Dtos;

/// <summary>A section of a list with its items in order.</summary>
public sealed record ListSectionDto
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public string Name { get; init; } = string.Empty;

    public ListSectionKind Kind { get; init; }

    public IReadOnlyList<ListItemDto> Items { get; init; } = [];
}
