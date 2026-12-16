using web.Components.Ui;
using web.Data.Models;
using web.Managers.GlucoseDevices.Dtos;
using web.Managers.GlucoseDevices.Rules;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Components.Dexcom;

/// <summary>How a sensor or an infusion set is shown – the same on the page, the tabs, the home screen and the screen saver. Pure functions – unit-tested.</summary>
public static class GlucoseDeviceLook
{
    public static IconName Icon(GlucoseDeviceKind kind) => kind == GlucoseDeviceKind.InfusionSet ? IconName.InfusionSet : IconName.Sensor;

    /// <summary>The CSS modifier: "ok", "soon" (yellow), "due" (red), "unknown" (no change registered).</summary>
    public static string CssName(GlucoseDeviceStatus status) => status switch
    {
        GlucoseDeviceStatus.Soon => "soon",
        GlucoseDeviceStatus.Due => "due",
        GlucoseDeviceStatus.Ok => "ok",
        _ => "unknown",
    };

    /// <summary>The warning icon beside soon and due, so colour never stands alone. Null when all is well.</summary>
    public static IconName? StatusIcon(GlucoseDeviceStatus status) => status switch
    {
        GlucoseDeviceStatus.Soon => IconName.AlertTriangle,
        GlucoseDeviceStatus.Due => IconName.AlertCircle,
        _ => null,
    };

    /// <summary>For screen readers and tooltips: "Sensor (CGM): 4 dage tilbage", "Indstik (pumpe): skal skiftes nu", "… ikke registreret".</summary>
    public static string Label(GlucoseDeviceDto device, DateTimeOffset now) =>
        $"{device.Kind.Label}: {device.LeftWords(now) ?? "skift ikke registreret"}";
}
