namespace web.Data.Models;

/// <summary>What a family member wears and has to change now and then. Stored as text.</summary>
public enum GlucoseDeviceKind
{
    /// <summary>"Sensor (CGM)": the glucose sensor, typically changed every 10 days.</summary>
    Sensor,

    /// <summary>"Indstik (pumpe)": the insulin pump's infusion set, typically changed every 3 days. Not for those on a pen.</summary>
    InfusionSet,
}
