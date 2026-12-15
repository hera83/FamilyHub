using web.Data.Models;

namespace web.Repositories.SchoolSchedules.Dtos;

/// <summary>A subject the family can pick in this schedule, with its colour in the timetable.</summary>
public sealed record SchoolSubjectDto
{
    public const int MaxNameLength = 30;

    public Guid Id { get; init; } = Guid.NewGuid();

    public required string Name { get; init; }

    /// <summary>The same calm palette as the family members (<c>--hub-person-*</c>), so night mode just works.</summary>
    public MemberColor Color { get; init; } = MemberColor.Stone;
}
