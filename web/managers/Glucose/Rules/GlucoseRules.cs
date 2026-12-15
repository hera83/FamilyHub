using web.Extensions;
using web.Managers.Glucose.Dtos;
using web.Repositories.GlucosePreferences.Dtos;

namespace web.Managers.Glucose.Rules;

/// <summary>The rules the page shows readings by. Pure functions – unit-tested.</summary>
public static class GlucoseRules
{
    /// <summary>
    /// A reading older than this is not shown as "now" – the number is replaced by a dash, like in the CGM apps.
    /// Dexcom measures every 5 minutes, so one missed reading is allowed for.
    /// </summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(8);

    public static GlucoseLevel Classify(double mmolL, GlucoseSettings settings) =>
        mmolL < (double)settings.LowMmolL ? GlucoseLevel.Low
        : mmolL > (double)settings.HighMmolL ? GlucoseLevel.High
        : GlucoseLevel.InRange;

    public static bool IsFresh(GlucoseReading reading, DateTimeOffset now) => now - reading.Time <= StaleAfter;

    extension(GlucoseLevel level)
    {
        /// <summary>"Lav", "I målområdet", "Høj" – always next to the colour, never instead of it.</summary>
        public string Label() => level switch
        {
            GlucoseLevel.Low => "Lav",
            GlucoseLevel.High => "Høj",
            _ => "I målområdet",
        };
    }

    extension(GlucoseSettings settings)
    {
        /// <summary>Within the limits, one decimal, and a known period: also for values saved by an older version or imported.</summary>
        public GlucoseSettings Normalized() => settings with
        {
            LowMmolL = Math.Round(Math.Clamp(settings.LowMmolL, GlucoseSettings.MinLow, GlucoseSettings.MaxLow), 1),
            HighMmolL = Math.Round(Math.Clamp(settings.HighMmolL, GlucoseSettings.MinHigh, GlucoseSettings.MaxHigh), 1),
            ChartHours = GlucoseSettings.ChartHourOptions.Contains(settings.ChartHours) ? settings.ChartHours : GlucoseSettings.DefaultChartHours,
            ShownMemberIds = settings.ShownMemberIds is { } ids ? [.. ids.Where(id => id != Guid.Empty).Distinct()] : null,
        };

        /// <summary>The members shown, in the order of <paramref name="members"/>: every member until the family has chosen.</summary>
        public IReadOnlyList<GlucoseMember> ShownOf(IReadOnlyList<GlucoseMember> members) => settings.ShownMemberIds is { } ids
            ? [.. members.Where(m => ids.Contains(m.Id))]
            : members;

        /// <summary>The settings as the repository stores them.</summary>
        public GlucosePreferenceDto ToPreferenceDto() => new()
        {
            LowMmolL = settings.LowMmolL,
            HighMmolL = settings.HighMmolL,
            ChartHours = settings.ChartHours,
            ShownMemberIds = settings.ShownMemberIds,
        };
    }

    extension(GlucosePreferenceDto preference)
    {
        /// <summary>The stored settings, kept within the limits.</summary>
        public GlucoseSettings ToSettings() => new GlucoseSettings
        {
            LowMmolL = preference.LowMmolL,
            HighMmolL = preference.HighMmolL,
            ChartHours = preference.ChartHours,
            ShownMemberIds = preference.ShownMemberIds,
        }.Normalized();
    }

    /// <summary>"8,5" – one decimal, Danish comma.</summary>
    public static string Format(double mmolL) => mmolL.ToString("0.0", DanishFormatHelper.Culture);

    /// <inheritdoc cref="Format(double)"/>
    public static string Format(decimal mmolL) => mmolL.ToString("0.0", DanishFormatHelper.Culture);

    /// <summary>"3,9–10,0 mmol/L".</summary>
    public static string RangeText(GlucoseSettings settings) => $"{Format(settings.LowMmolL)}–{Format(settings.HighMmolL)} mmol/L";

    /// <summary>"Lige nu", "4 min siden", "1 t 5 min siden", "over et døgn siden".</summary>
    public static string Age(DateTimeOffset time, DateTimeOffset now) =>
        now - time < TimeSpan.FromMinutes(1) ? "Lige nu" : Elapsed(time, now) + " siden";

    /// <summary>"0 min", "23 min", "1 t 5 min", "2 timer", "over et døgn".</summary>
    public static string Elapsed(DateTimeOffset time, DateTimeOffset now)
    {
        var age = now - time;
        if (age >= TimeSpan.FromDays(1))
        {
            return "over et døgn";
        }

        // Whole minutes passed (never rounded up), so "8 min" really is 8 minutes or more.
        return DanishFormatHelper.Duration(TimeSpan.FromMinutes(Math.Max(0, Math.Floor(age.TotalMinutes))));
    }

    /// <summary>"21:45" today, "i går 21:45", or "fre 2. okt. 21:45" – in the household's time zone.</summary>
    public static string When(DateTimeOffset time, DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(time, zone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var day = DateOnly.FromDateTime(local.DateTime);
        var clock = DanishFormatHelper.Time(TimeOnly.FromDateTime(local.DateTime));
        return (today.DayNumber - day.DayNumber) switch
        {
            0 => clock,
            1 => $"i går {clock}",
            _ => $"{DanishFormatHelper.ShortDate(day)} {clock}",
        };
    }

    /// <summary>"1 t", "24 t" – the graph's period buttons.</summary>
    public static string HoursLabel(int hours) => $"{hours} t";

    /// <summary>"Sidste time", "Sidste 3 timer".</summary>
    public static string HoursTitle(int hours) => hours == 1 ? "Sidste time" : $"Sidste {hours} timer";
}
