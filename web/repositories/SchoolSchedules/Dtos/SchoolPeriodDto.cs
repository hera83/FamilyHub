using System.Text.Json.Serialization;

namespace web.Repositories.SchoolSchedules.Dtos;

/// <summary>One row in the timetable: a lesson or a break, with its times.</summary>
public sealed record SchoolPeriodDto
{
    public const int MaxLabelLength = 24;

    public Guid Id { get; init; } = Guid.NewGuid();

    public PeriodKind Kind { get; init; }

    public TimeOnly Start { get; init; }

    public TimeOnly End { get; init; }

    /// <summary>"Frikvarter", "Spisepause" … – only for breaks.</summary>
    public string? Label { get; init; }

    [JsonIgnore]
    public bool IsBreak => Kind == PeriodKind.Break;

    [JsonIgnore]
    public int Minutes => (int)(End - Start).TotalMinutes;
}
