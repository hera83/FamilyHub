using System.Text.Json.Serialization;

namespace web.Repositories.SchoolSchedules.Dtos;

/// <summary>
/// What happens in one lesson on one day. Most cells have one subject every week; some alternate between
/// odd and even weeks ("Billedkunst uge 1 / Tysk uge 2").
/// </summary>
public sealed record ScheduleCellDto
{
    public const int MaxNoteLength = 40;

    public DayOfWeek Day { get; init; }

    public Guid PeriodId { get; init; }

    /// <summary>The subject every week – or in the odd weeks when <see cref="AlternatesWeekly"/>.</summary>
    public Guid? SubjectId { get; init; }

    public bool AlternatesWeekly { get; init; }

    /// <summary>The subject in the even weeks. Only used when <see cref="AlternatesWeekly"/>.</summary>
    public Guid? EvenWeekSubjectId { get; init; }

    /// <summary>"Lokale 64", "Husk idrætstøj" – shown under the subject.</summary>
    public string? Note { get; init; }

    /// <summary>The subject in the given ISO week (odd/even decides when the cell alternates).</summary>
    public Guid? SubjectInWeek(int isoWeek) => AlternatesWeekly && isoWeek % 2 == 0 ? EvenWeekSubjectId : SubjectId;

    [JsonIgnore]
    public bool IsEmpty => SubjectId is null && EvenWeekSubjectId is null && string.IsNullOrWhiteSpace(Note);
}
