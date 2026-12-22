using web.Data.Models;
using web.Repositories.SchoolSchedules.Dtos;

namespace web.Managers.SchoolSchedules.Rules;

/// <summary>
/// Changes to a schedule and the clean-up before every save – pure functions shared by the manager, the import and the
/// screens, so the rules are in one place.
/// </summary>
public static class ScheduleEdits
{
    /// <summary>The most schedules a household can have.</summary>
    public const int MaxSchedules = 12;

    /// <summary>Every schedule cleaned up, without duplicates, at most <see cref="MaxSchedules"/>.</summary>
    public static IReadOnlyList<SchoolScheduleDto> Normalized(IEnumerable<SchoolScheduleDto?>? schedules) =>
        [.. (schedules ?? []).OfType<SchoolScheduleDto>().DistinctBy(s => s.Id).Take(MaxSchedules).Select(s => s.Normalized())];

    extension(SchoolScheduleDto schedule)
    {
        /// <summary>The cell replaced (or removed, when empty) – everything else untouched.</summary>
        public SchoolScheduleDto WithCell(ScheduleCellDto cell)
        {
            var others = schedule.Cells.Where(c => c.Day != cell.Day || c.PeriodId != cell.PeriodId);
            return schedule with { Cells = cell.IsEmpty ? [.. others] : [.. others, cell] };
        }

        /// <summary>
        /// Changes one lesson's adjustment, starting from the one saved (or <paramref name="lesson"/>), so a note and "Skjul" from
        /// two screens never overwrite each other. Removed when it ends up empty; adjustments before <paramref name="keepFrom"/> go.
        /// </summary>
        public SchoolScheduleDto WithAdjustment(LessonAdjustmentDto lesson, Func<LessonAdjustmentDto, LessonAdjustmentDto> change, DateOnly keepFrom)
        {
            var updated = change(schedule.FindAdjustment(lesson) ?? lesson);
            var others = schedule.Adjustments.Where(a => !a.IsSameLesson(lesson) && a.Date >= keepFrom);
            return schedule with { Adjustments = updated.IsEmpty ? [.. others] : [.. others, updated] };
        }

        /// <summary>The plain timetable, as the settings show it – nothing hidden, no notes for a single day, no holidays.</summary>
        public SchoolScheduleDto WithoutAdjustments() => schedule with { Adjustments = [], Holidays = [] };

        /// <summary>
        /// Cleans up before saving – also old data edited by hand: valid grade and letter, trimmed names,
        /// periods in order without zero-length rows, no cells pointing at rows or subjects that are gone, and valid holidays.
        /// </summary>
        public SchoolScheduleDto Normalized()
        {
            var subjects = (schedule.Subjects ?? [])
                .Where(s => s is not null && !string.IsNullOrWhiteSpace(s.Name))
                .Select(s => s with
                {
                    Name = Truncate(s.Name.Trim(), SchoolSubjectDto.MaxNameLength),
                    Color = Enum.IsDefined(s.Color) ? s.Color : MemberColor.Stone,
                })
                .DistinctBy(s => s.Id)
                .DistinctBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .Take(SchoolScheduleDto.MaxSubjects)
                .ToList();

            var periods = (schedule.Periods ?? [])
                .Where(p => p is not null && p.End > p.Start && Enum.IsDefined(p.Kind))
                .DistinctBy(p => p.Id)
                .Select(p => p with
                {
                    Label = p.IsBreak ? Truncate(string.IsNullOrWhiteSpace(p.Label) ? "Pause" : p.Label.Trim(), SchoolPeriodDto.MaxLabelLength) : null,
                })
                .OrderBy(p => p.Start)
                .ThenBy(p => p.End)
                .Take(SchoolScheduleDto.MaxPeriods)
                .ToList();

            var lessonIds = periods.Where(p => !p.IsBreak).Select(p => p.Id).ToHashSet();
            var subjectIds = subjects.Select(s => s.Id).ToHashSet();
            Guid? Known(Guid? id) => id is { } value && subjectIds.Contains(value) ? value : null;

            var cells = (schedule.Cells ?? [])
                .Where(c => c is not null && SchoolScheduleDto.SchoolDays.Contains(c.Day) && lessonIds.Contains(c.PeriodId))
                .Select(c =>
                {
                    var odd = Known(c.SubjectId);
                    var even = c.AlternatesWeekly ? Known(c.EvenWeekSubjectId) : null;
                    var alternates = c.AlternatesWeekly && odd != even;
                    var note = string.IsNullOrWhiteSpace(c.Note) ? null : Truncate(c.Note.Trim(), ScheduleCellDto.MaxNoteLength);
                    return c with { SubjectId = odd, AlternatesWeekly = alternates, EvenWeekSubjectId = alternates ? even : null, Note = note };
                })
                .Where(c => !c.IsEmpty)
                .Reverse()
                .DistinctBy(c => (c.Day, c.PeriodId))
                .Reverse()
                .ToList();

            // A row removed in the settings takes its adjustments along; calendar lessons are kept while the link is away.
            var adjustments = (schedule.Adjustments ?? [])
                .Where(a => a is not null && (a.PeriodId is { } row ? a.LessonKey is null && lessonIds.Contains(row) : !string.IsNullOrWhiteSpace(a.LessonKey)))
                .Select(a => a with
                {
                    Note = string.IsNullOrWhiteSpace(a.Note) ? null : Truncate(a.Note.Trim(), LessonAdjustmentDto.MaxNoteLength),
                    Title = Truncate((a.Title ?? "").Trim(), LessonAdjustmentDto.MaxTitleLength),
                })
                .Where(a => !a.IsEmpty)
                .Reverse()
                .DistinctBy(a => (a.LessonKey, a.LessonKey is null ? a.PeriodId : null, a.LessonKey is null ? a.Date : default))
                .Take(SchoolScheduleDto.MaxAdjustments)
                .Reverse()
                .ToList();

            var level = Enum.IsDefined(schedule.Level) ? schedule.Level : SchoolLevel.PrimarySchool;
            var letter = schedule.ClassLetter?.Trim().ToUpperInvariant();
            return schedule with
            {
                Level = level,
                FeedUrl = string.IsNullOrWhiteSpace(schedule.FeedUrl) ? null : schedule.FeedUrl.Trim(),
                Grade = Math.Clamp(schedule.Grade, level.MinGrade(), level.MaxGrade()),
                ClassLetter = level.HasClassLetter() && letter is not null && SchoolScheduleDto.ClassLetters.Contains(letter) ? letter : null,
                Subjects = subjects,
                Periods = periods,
                Cells = cells,
                Adjustments = adjustments,
                Holidays = SchoolHolidays.Normalized(schedule.Holidays),
            };
        }
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max].TrimEnd();
}
