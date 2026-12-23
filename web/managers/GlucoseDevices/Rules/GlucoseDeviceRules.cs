using web.Data.Models;
using web.Extensions;
using web.Managers.GlucoseDevices.Dtos;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Managers.GlucoseDevices.Rules;

/// <summary>
/// The sensor and the infusion set: names, standard intervals, when to change and the Danish texts. Pure functions, unit-tested.
/// The time left is counted in hours (the device's life), so across a daylight saving change the clock time moves an hour.
/// </summary>
public static class GlucoseDeviceRules
{
    public const int MinIntervalDays = 1;

    public const int MaxIntervalDays = 30;

    /// <summary>Less than this left is "soon".</summary>
    public static readonly TimeSpan SoonWithin = TimeSpan.FromDays(1);

    /// <summary>A change time up to this far ahead (a clock a little fast, a time rounded up) counts as now.</summary>
    public static readonly TimeSpan FutureTolerance = TimeSpan.FromMinutes(15);

    /// <summary>The order they are shown in.</summary>
    public static IReadOnlyList<GlucoseDeviceKind> All { get; } = [GlucoseDeviceKind.Sensor, GlucoseDeviceKind.InfusionSet];

    /// <summary>Days within <see cref="MinIntervalDays"/>-<see cref="MaxIntervalDays"/>.</summary>
    public static int ClampInterval(int days) => Math.Clamp(days, MinIntervalDays, MaxIntervalDays);

    extension(GlucoseDeviceKind kind)
    {
        /// <summary>"Sensor (CGM)", "Indstik (pumpe)".</summary>
        public string Label => kind == GlucoseDeviceKind.InfusionSet ? "Indstik (pumpe)" : "Sensor (CGM)";

        /// <summary>"sensor", "indstik" – inside a sentence.</summary>
        public string Noun => kind == GlucoseDeviceKind.InfusionSet ? "indstik" : "sensor";

        /// <summary>"sensoren", "indstikket" – "Hvornår blev indstikket skiftet?".</summary>
        public string Definite => kind == GlucoseDeviceKind.InfusionSet ? "indstikket" : "sensoren";

        /// <summary>10 days for a sensor, 3 days for an infusion set.</summary>
        public int DefaultIntervalDays => kind == GlucoseDeviceKind.InfusionSet ? 3 : 10;

        /// <summary>"Skiftet" asks for what the box says (<see cref="GlucoseDeviceProducts"/>): only the sensor, which can be claimed.</summary>
        public bool HasProduct => kind == GlucoseDeviceKind.Sensor;
    }

    extension(GlucoseDeviceDto device)
    {
        /// <summary>When it has to be changed, or null when no change is registered.</summary>
        public DateTimeOffset? DueAt => device.ChangedAt?.AddDays(device.IntervalDays);

        /// <summary>The time left (negative when overdue), or null when no change is registered.</summary>
        public TimeSpan? TimeLeft(DateTimeOffset now) => device.DueAt - now;

        public GlucoseDeviceStatus Status(DateTimeOffset now) => device.TimeLeft(now) switch
        {
            null => GlucoseDeviceStatus.NotRegistered,
            { } left when left <= TimeSpan.Zero => GlucoseDeviceStatus.Due,
            { } left when left < SoonWithin => GlucoseDeviceStatus.Soon,
            _ => GlucoseDeviceStatus.Ok,
        };

        /// <summary>How much of the interval is left, from 1 (just changed) to 0 (due), or null when no change is registered.</summary>
        public double? LeftFraction(DateTimeOffset now) => device.TimeLeft(now) is { } left
            ? Math.Clamp(left / TimeSpan.FromDays(Math.Max(1, device.IntervalDays)), 0, 1)
            : null;

        /// <summary>"4 d", "9 t", "35 min", "nu", or null when no change is registered. For tabs and the screen saver.</summary>
        public string? ShortLeftText(DateTimeOffset now) => device.TimeLeft(now) switch
        {
            null => null,
            { } left when left <= TimeSpan.Zero => "nu",
            { } left when left >= TimeSpan.FromDays(1) => $"{(int)left.TotalDays} d",
            { } left when left >= TimeSpan.FromHours(1) => $"{(int)left.TotalHours} t",
            { } left => $"{Math.Max(1, (int)left.TotalMinutes)} min",
        };

        /// <summary>"4 dage tilbage", "1 time tilbage", "35 minutter tilbage", "skal skiftes nu", or null when no change is registered.</summary>
        public string? LeftWords(DateTimeOffset now) => device.TimeLeft(now) switch
        {
            null => null,
            { } left when left <= TimeSpan.Zero => "skal skiftes nu",
            { } left when left >= TimeSpan.FromDays(1) => Count((int)left.TotalDays, "dag", "dage") + " tilbage",
            { } left when left >= TimeSpan.FromHours(1) => Count((int)left.TotalHours, "time", "timer") + " tilbage",
            { } left => Count(Math.Max(1, (int)left.TotalMinutes), "minut", "minutter") + " tilbage",
        };

        /// <summary>
        /// "skiftes i morgen kl. 07:00", "skiftes fredag kl. 07:00", "skulle skiftes i dag kl. 07:00", or null when no change
        /// is registered. In the household's time zone.
        /// </summary>
        public string? DueText(DateTimeOffset now, TimeZoneInfo timeZone) => device.DueAt is { } due
            ? (due <= now ? "skulle skiftes " : "skiftes ") + When(due, now, timeZone)
            : null;

        /// <summary>
        /// "skift indstik i morgen kl. 07:00" (soon) or "skift indstik nu" (due), otherwise null. For the home screen card, which only
        /// speaks up when it is time.
        /// </summary>
        public string? ReminderText(DateTimeOffset now, TimeZoneInfo timeZone) => device.Status(now) switch
        {
            GlucoseDeviceStatus.Soon => $"skift {device.Kind.Noun} {When(device.DueAt!.Value, now, timeZone)}",
            GlucoseDeviceStatus.Due => $"skift {device.Kind.Noun} nu",
            _ => null,
        };

        /// <summary>"skiftet i går kl. 19:30", or null when no change is registered.</summary>
        public string? ChangedText(DateTimeOffset now, TimeZoneInfo timeZone) =>
            device.ChangedAt is { } changed ? "skiftet " + When(changed, now, timeZone) : null;
    }

    /// <summary>"1 dag", "4 dage".</summary>
    public static string Count(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

    /// <summary>
    /// The moment a local day and clock time (minutes after midnight) is in <paramref name="timeZone"/>. A time that does not exist
    /// (when summer time starts) gets the offset from before the change.
    /// </summary>
    public static DateTimeOffset LocalTime(DateOnly date, int minutes, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue).AddMinutes(Math.Clamp(minutes, 0, 24 * 60 - 1));
        return new DateTimeOffset(local, timeZone.GetUtcOffset(local));
    }

    /// <summary>"i dag kl. 07:00", "i morgen kl. 07:00", "i går kl. 07:00", "fredag kl. 07:00" (the coming week), "ons. 23. dec. kl. 07:00".</summary>
    public static string When(DateTimeOffset time, DateTimeOffset now, TimeZoneInfo timeZone)
    {
        var local = TimeZoneInfo.ConvertTime(time, timeZone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
        var date = DateOnly.FromDateTime(local.DateTime);
        var day = (date.DayNumber - today.DayNumber) switch
        {
            0 => "i dag",
            1 => "i morgen",
            -1 => "i går",
            > 1 and < 7 => date.ToString("dddd", DanishFormatHelper.Culture),
            _ => DanishFormatHelper.ShortDate(date),
        };
        return $"{day} kl. {DanishFormatHelper.Time(TimeOnly.FromDateTime(local.DateTime))}";
    }
}
