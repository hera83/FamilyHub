namespace web.Managers.GlucoseDevices.Dtos;

/// <summary>The outcome of registering that a sensor or an infusion set was changed.</summary>
public enum DeviceChangeResult
{
    Registered,

    /// <summary>The member does not use that device (switched off on another screen meanwhile).</summary>
    NotUsed,

    /// <summary>The time is in the future.</summary>
    InFuture,

    /// <summary>What the box says does not hang together: "Fremstillet" is after "Holdbarhed". Nothing is saved.</summary>
    InvalidProduct,
}
