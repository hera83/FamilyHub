namespace web.Managers.Glucose.Dtos;

/// <summary>Which way the glucose is heading: Dexcom's own trend names, as the API sends them.</summary>
public enum GlucoseTrend
{
    /// <summary>No trend, or one this version does not know.</summary>
    Unknown,

    DoubleUp,
    SingleUp,
    FortyFiveUp,
    Flat,
    FortyFiveDown,
    SingleDown,
    DoubleDown,

    /// <summary>The sensor could not work out a trend (e.g. just after start).</summary>
    NotComputable,

    /// <summary>Changing faster than the sensor can measure.</summary>
    RateOutOfRange,
}
