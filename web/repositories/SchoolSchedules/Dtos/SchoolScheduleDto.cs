using web.Data.Models;

namespace web.Repositories.SchoolSchedules.Dtos;

/// <summary>
/// One child's weekly timetable, Monday to Friday. Subjects, periods, cells and adjustments belong to the schedule and are
/// always read and saved with it. Changes and the clean-up before saving are in <c>ScheduleEdits</c>.
/// </summary>
public sealed record SchoolScheduleDto
{
    public const int MaxPeriods = 16;
    public const int MaxSubjects = 30;

    /// <summary>Plenty for a few weeks ahead – the newest are kept.</summary>
    public const int MaxAdjustments = 300;

    /// <summary>Holidays that are not over yet – plenty for a couple of school years.</summary>
    public const int MaxHolidays = 50;

    /// <summary>The longest calendar link that is kept.</summary>
    public const int MaxFeedUrlLength = 2000;

    /// <summary>The class letters offered in the settings – "6.a", "0.b", "2.b".</summary>
    public static IReadOnlyList<string> ClassLetters { get; } = ["A", "B", "C", "D", "E", "F"];

    public static IReadOnlyList<DayOfWeek> SchoolDays { get; } =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>The child (the family member's id) – gives the name and colour.</summary>
    public Guid MemberId { get; init; }

    /// <summary>Folkeskole, gymnasium or universitet – missing in older files, which are all folkeskole.</summary>
    public SchoolLevel Level { get; init; }

    /// <summary>The class (0–10), the gymnasium year (1–3) or the semester (1–12) – see <c>SchoolLevels</c>.</summary>
    public int Grade { get; init; }

    /// <summary>"A", "B" … or null. Not used at a university.</summary>
    public string? ClassLetter { get; init; }

    public IReadOnlyList<SchoolSubjectDto> Subjects { get; init; } = [];

    /// <summary>Lessons and breaks, ordered by start time.</summary>
    public IReadOnlyList<SchoolPeriodDto> Periods { get; init; } = [];

    public IReadOnlyList<ScheduleCellDto> Cells { get; init; } = [];

    /// <summary>Lessons hidden or given a note on one date – from this week on (older ones are dropped on the next change).</summary>
    public IReadOnlyList<LessonAdjustmentDto> Adjustments { get; init; } = [];

    /// <summary>The child's holidays, in order – no school on those days (<c>SchoolHolidays</c>). Older ones go on the next change.</summary>
    public IReadOnlyList<SchoolHolidayDto> Holidays { get; init; } = [];

    /// <summary>
    /// Optional iCalendar link (e.g. Moodle's calendar export) – then the lessons come from the school's calendar and keep
    /// themselves up to date. It holds a private key, so it stays on the server and the screen only shows the host.
    /// </summary>
    public string? FeedUrl { get; init; }

    public SchoolSubjectDto? FindSubject(Guid? id) => id is { } value ? Subjects.FirstOrDefault(s => s.Id == value) : null;

    public SchoolPeriodDto? FindPeriod(Guid id) => Periods.FirstOrDefault(p => p.Id == id);

    public ScheduleCellDto? CellAt(DayOfWeek day, Guid periodId) => Cells.FirstOrDefault(c => c.Day == day && c.PeriodId == periodId);

    /// <summary>What the family has done to the lesson – null when nothing.</summary>
    public LessonAdjustmentDto? FindAdjustment(LessonAdjustmentDto lesson) => Adjustments.FirstOrDefault(a => a.IsSameLesson(lesson));
}
