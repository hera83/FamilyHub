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

        /// <summary>10 days for a sensor, 3 days for an infusion set.</summary>
        public int DefaultIntervalDays => kind == GlucoseDeviceKind.InfusionSet ? 3 : 10;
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

        /// <summary>"4 d", "9 t", "35 min", "nu", or null when no change is registered. For tabs and the screen saver.</summary>
        public string? ShortLeftText(DateTimeOffset now) => device.TimeLeft(now) switch
        {
            null => null,
            { } left when left <= TimeSpan.Zero => "nu",
            { } left when left >= TimeSpan.FromDays(1) => $"{(int)left.TotalDays} d",
            { } left when left >= TimeSpan.FromHours(1) => $"{(int)left.TotalHours} t",
            { } left => $"{Math.Max(1, (int)left.TotalMinutes)} min",
        };

        /// <summary>
        /// "skiftes i morgen kl. 07:00", "skiftes fredag kl. 07:00", "skulle have været skiftet i dag kl. 07:00", or null when no change
        /// is registered. In the household's time zone.
        /// </summary>
        public string? DueText(DateTimeOffset now, TimeZoneInfo timeZone) => device.DueAt is { } due
            ? (due <= now ? "skulle have været skiftet " : "skiftes ") + When(due, now, timeZone)
            : null;

        /// <summary>"skiftet i går kl. 19:30", or null when no change is registered.</summary>
        public string? ChangedText(DateTimeOffset now, TimeZoneInfo timeZone) =>
            device.ChangedAt is { } changed ? "skiftet " + When(changed, now, timeZone) : null;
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
