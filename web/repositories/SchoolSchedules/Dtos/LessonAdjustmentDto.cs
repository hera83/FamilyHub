using System.Text.Json.Serialization;

namespace web.Repositories.SchoolSchedules.Dtos;

/// <summary>
/// One lesson on one date as the family has changed it on the school page: hidden (e.g. cancelled) and/or a note for
/// that day only. A lesson in the fixed timetable is its row on the date; one from the school's calendar is its key
/// (<c>FeedChanges.KeyOf</c> – one occurrence, so it follows the lesson if it is moved).
/// </summary>
public sealed record LessonAdjustmentDto
{
    public const int MaxNoteLength = 60;
    public const int MaxTitleLength = 120;

    /// <summary>The lesson's date – decides which week the adjustment belongs to.</summary>
    public DateOnly Date { get; init; }

    /// <summary>The row in the fixed timetable – null for a lesson from the calendar.</summary>
    public Guid? PeriodId { get; init; }

    /// <summary>The calendar lesson's key – null for a lesson in the fixed timetable.</summary>
    public string? LessonKey { get; init; }

    public bool Hidden { get; init; }

    /// <summary>"Husk madpakke" – shown under the lesson that day, after the timetable's own note.</summary>
    public string? Note { get; init; }

    /// <summary>The subject when it was adjusted – for the list of hidden lessons, also if the lesson is gone later.</summary>
    public string Title { get; init; } = "";

    public TimeOnly Start { get; init; }

    public TimeOnly End { get; init; }

    [JsonIgnore]
    public bool IsEmpty => !Hidden && string.IsNullOrWhiteSpace(Note);

    /// <summary>A lesson in the fixed timetable on a date.</summary>
    public static LessonAdjustmentDto ForPeriod(DateOnly date, SchoolPeriodDto period, string title) =>
        new() { Date = date, PeriodId = period.Id, Title = title, Start = period.Start, End = period.End };

    /// <summary>True when both are about the same lesson (the calendar key – or the row on the same date).</summary>
    public bool IsSameLesson(LessonAdjustmentDto other) => LessonKey is not null
        ? LessonKey == other.LessonKey
        : other.LessonKey is null && PeriodId == other.PeriodId && Date == other.Date;
}
