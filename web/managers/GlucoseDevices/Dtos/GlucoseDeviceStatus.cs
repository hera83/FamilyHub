namespace web.Managers.GlucoseDevices.Dtos;

/// <summary>How soon a sensor or an infusion set has to be changed.</summary>
public enum GlucoseDeviceStatus
{
    /// <summary>No change registered yet, so the time left is unknown.</summary>
    NotRegistered,

    /// <summary>More than a day left.</summary>
    Ok,

    /// <summary>Less than a day left: change it before it is due, e.g. the evening before.</summary>
    Soon,

    /// <summary>The time is up.</summary>
    Due,
}
