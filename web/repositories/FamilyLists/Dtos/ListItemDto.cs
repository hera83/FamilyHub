using web.Data.Models;

namespace web.Repositories.FamilyLists.Dtos;

/// <summary>A line in a section. Which fields are used depends on the section's kind.</summary>
public sealed record ListItemDto
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public string Text { get; init; } = string.Empty;

    public string Note { get; init; } = string.Empty;

    /// <summary>Who it is about, typed freely ("Mormor"). Empty when <see cref="MemberId"/> is set or nobody is chosen.</summary>
    public string Person { get; init; } = string.Empty;

    /// <summary>A family member from the household.</summary>
    public Guid? MemberId { get; init; }

    /// <summary>A price or cost in kroner. Null = none.</summary>
    public decimal? Amount { get; init; }

    /// <summary>How many people (guests). 1 for everything else.</summary>
    public int Count { get; init; } = 1;

    public ListItemStatus Status { get; init; }

    public DateTime CreatedAt { get; init; }
}
