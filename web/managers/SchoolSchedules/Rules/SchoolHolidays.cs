using web.Extensions;
using web.Repositories.SchoolSchedules.Dtos;

namespace web.Managers.SchoolSchedules.Rules;

/// <summary>
/// A child's holidays – pure functions shared by the manager, <see cref="SchoolWeek"/> and the screens. A holiday day has no
/// school: no lessons (also none from the school's calendar), no "Fri 14:15" and nothing on the home screen card.
/// </summary>
public static class SchoolHolidays
{
    /// <summary>"Ferie" – the timetable's column, the tab and the home screen card.</summary>
    public const string Text = "Ferie";

    extension(SchoolScheduleDto schedule)
    {
        /// <summary>The holiday that includes the date – null on a day with school.</summary>
        public SchoolHolidayDto? HolidayOn(DateOnly date) => schedule.Holidays.FirstOrDefault(h => h.Includes(date));

        public bool IsOnHoliday(DateOnly date) => schedule.HolidayOn(date) is not null;

        /// <summary>The holidays that are not over by <paramref name="today"/>, the first first – for the list in the dialog.</summary>
        public IReadOnlyList<SchoolHolidayDto> HolidaysFrom(DateOnly today) =>
            [.. schedule.Holidays.Where(h => h.To >= today).OrderBy(h => h.From).ThenBy(h => h.To)];

        /// <summary>
        /// The holiday added. One that overlaps another, or only has a weekend between them, becomes one holiday with it (as long
        /// as it stays within <see cref="SchoolHolidayDto.MaxDays"/>), so the list never shows the same holiday twice.
        /// Holidays that were over before <paramref name="keepFrom"/> go.
        /// </summary>
        public SchoolScheduleDto WithHoliday(DateOnly from, DateOnly to, DateOnly keepFrom)
        {
            var added = new SchoolHolidayDto { From = from <= to ? from : to, To = from <= to ? to : from };
            var all = schedule.Holidays.Where(h => h.To >= keepFrom).Append(added).OrderBy(h => h.From).ThenBy(h => h.To);

            List<SchoolHolidayDto> merged = [];
            foreach (var holiday in all)
            {
                if (merged.Count > 0 && merged[^1] is var last && Touches(last, holiday) && Length(last.From, Max(last.To, holiday.To)) <= SchoolHolidayDto.MaxDays)
                {
                    merged[^1] = last with { To = Max(last.To, holiday.To) };
                }
                else
                {
                    merged.Add(holiday);
                }
            }

            return schedule with { Holidays = merged };
        }

        /// <summary>The holiday removed – everything else untouched.</summary>
        public SchoolScheduleDto WithoutHoliday(Guid id) => schedule with { Holidays = [.. schedule.Holidays.Where(h => h.Id != id)] };

        /// <summary>The schedule as it is every week – for the settings, where a holiday must never grey out the timetable.</summary>
        public SchoolScheduleDto WithoutHolidays() => schedule with { Holidays = [] };
    }

    /// <summary>Cleans up before saving: first day before last, at most <see cref="SchoolHolidayDto.MaxDays"/> days, no duplicates, in order.</summary>
    public static IReadOnlyList<SchoolHolidayDto> Normalized(IEnumerable<SchoolHolidayDto?>? holidays) =>
    [
        .. (holidays ?? [])
            .OfType<SchoolHolidayDto>()
            .Select(h => h.From <= h.To ? h : h with { From = h.To, To = h.From })
            .Select(h => Length(h.From, h.To) <= SchoolHolidayDto.MaxDays ? h : h with { To = h.From.AddDays(SchoolHolidayDto.MaxDays - 1) })
            .DistinctBy(h => h.Id)
            .OrderBy(h => h.From)
            .ThenBy(h => h.To)
            .Take(SchoolScheduleDto.MaxHolidays),
    ];

    /// <summary>Days from the first to the last, both included.</summary>
    public static int Length(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber + 1;

    /// <summary>Monday to Friday from the first to the last day, both included – "5 skoledage".</summary>
    public static int SchoolDayCount(DateOnly from, DateOnly to)
    {
        var count = 0;
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (ScheduleRules.IsSchoolDay(date.DayOfWeek))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>"1 skoledag", "5 skoledage" – "Ingen skoledage" for a weekend.</summary>
    public static string SchoolDaysText(int count) => count switch
    {
        0 => "Ingen skoledage",
        1 => "1 skoledag",
        _ => $"{count} skoledage",
    };

    /// <summary>"16.–20. februar", "28. september – 2. oktober" – "16. februar" for one day.</summary>
    public static string RangeText(SchoolHolidayDto holiday) => holiday.From == holiday.To
        ? DanishFormatHelper.LongDayMonth(holiday.From)
        : DanishFormatHelper.DayRange(holiday.From, holiday.To);

    /// <summary>"5 skoledage · nu", "5 skoledage · i morgen", "5 skoledage · om 3 uger" – for the list in the dialog.</summary>
    public static string SummaryText(SchoolHolidayDto holiday, DateOnly today) =>
        $"{SchoolDaysText(SchoolDayCount(holiday.From, holiday.To))} · {WhenText(holiday, today)}";

    /// <summary>"Mandag 16. februar – fredag 20. februar · 5 skoledage" – the period being added, under the dates.</summary>
    public static string PeriodText(DateOnly from, DateOnly to)
    {
        string Date(DateOnly date) => from.Year == to.Year ? DanishFormatHelper.LongDate(date) : DanishFormatHelper.LongDateWithYear(date);

        var days = SchoolDaysText(SchoolDayCount(from, to));
        return from == to
            ? $"{Date(from)} · {days.ToLower(DanishFormatHelper.Culture)}"
            : $"{Date(from)} – {Date(to).ToLower(DanishFormatHelper.Culture)} · {days.ToLower(DanishFormatHelper.Culture)}";
    }

    /// <summary>"nu", "i morgen", "om 5 dage", "om 3 uger", "om 6 måneder".</summary>
    private static string WhenText(SchoolHolidayDto holiday, DateOnly today)
    {
        if (holiday.Includes(today))
        {
            return "nu";
        }

        var days = holiday.From.DayNumber - today.DayNumber;
        return days switch
        {
            1 => "i morgen",
            < 14 => $"om {days} dage",
            < 60 => $"om {days / 7} uger",
            _ => $"om {days / 30} måneder",
        };
    }

    /// <summary>True when the second starts at the latest on the first school day after the first ends (only a weekend between).</summary>
    private static bool Touches(SchoolHolidayDto first, SchoolHolidayDto second) => second.From <= NextSchoolDay(first.To);

    private static DateOnly NextSchoolDay(DateOnly date)
    {
        var next = date.AddDays(1);
        while (!ScheduleRules.IsSchoolDay(next.DayOfWeek))
        {
            next = next.AddDays(1);
        }

        return next;
    }

    private static DateOnly Max(DateOnly first, DateOnly second) => first >= second ? first : second;
}
