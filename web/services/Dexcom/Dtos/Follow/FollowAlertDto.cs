namespace web.Services.Dexcom.Dtos.Follow;

/// <summary>One of a follower's alerts.</summary>
public sealed record FollowAlertDto
{
    public bool? IsEnabled { get; init; }

    /// <summary>mmol/L (2.2–22.2): high fires above it, low below it. In an answer urgent low has its fixed limit and no data null.</summary>
    public double? Threshold { get; init; }

    /// <summary>Minutes the state must last before the alert fires (0–1440).</summary>
    public int? DelayMinutes { get; init; }

    /// <summary>Minutes before the alert repeats (0–1440). 0 = it does not repeat.</summary>
    public int? RepeatMinutes { get; init; }
}
