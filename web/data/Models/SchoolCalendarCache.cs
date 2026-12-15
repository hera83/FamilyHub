namespace web.Data.Models;

/// <summary>
/// The last fetched lessons of one schedule's calendar link, with the changes nobody has marked as seen. One row per schedule.
/// No foreign key to <see cref="SchoolSchedule"/>: a removed schedule can be put back ("Fortryd") with its lessons.
/// </summary>
public class SchoolCalendarCache : EntityBase
{
    public const int MaxSourceLength = 64;
    public const int MaxJsonLength = 16 * 1024 * 1024;

    public Guid ScheduleId { get; set; }

    /// <summary>When the lessons were fetched (UTC).</summary>
    public DateTime FetchedAt { get; set; }

    /// <summary>A fingerprint of the address the lessons came from – never the link itself.</summary>
    public string? Source { get; set; }

    /// <summary>JSON: the lessons in the household's own time, exactly as fetched.</summary>
    public string Events { get; set; } = "[]";

    /// <summary>JSON: the changes nobody has marked as seen yet.</summary>
    public string Changes { get; set; } = "[]";
}
