namespace web.Data.Models;

/// <summary>
/// One child's weekly timetable. The schedule's own values are columns; its subjects, periods, cells and adjustments are
/// JSON, because they belong to the schedule, have their ids inside it and are always read and saved with it.
/// </summary>
public class SchoolSchedule : EntityBase
{
    public const int MaxClassLetterLength = 2;
    public const int MaxFeedUrlLength = 2000;
    public const int MaxJsonLength = 1024 * 1024;

    /// <summary>The family member (its id). No foreign key: a schedule outlives a removed member.</summary>
    public Guid MemberId { get; set; }

    public SchoolLevel Level { get; set; }

    public int Grade { get; set; }

    public string? ClassLetter { get; set; }

    /// <summary>The order of the tabs and the settings list (0 first).</summary>
    public int Position { get; set; }

    /// <summary>The calendar link (iCal). It holds a private key: never logged, the screen only shows the host.</summary>
    public string? FeedUrl { get; set; }

    /// <summary>JSON: the subjects with id, name and colour.</summary>
    public string Subjects { get; set; } = "[]";

    /// <summary>JSON: the lessons and breaks with id, kind, start, end and label.</summary>
    public string Periods { get; set; } = "[]";

    /// <summary>JSON: the cells (day, period, subjects and note).</summary>
    public string Cells { get; set; } = "[]";

    /// <summary>JSON: lessons hidden or given a note on one date.</summary>
    public string Adjustments { get; set; } = "[]";

    /// <summary>JSON: the child's holidays (id, first and last day off).</summary>
    public string Holidays { get; set; } = "[]";
}
