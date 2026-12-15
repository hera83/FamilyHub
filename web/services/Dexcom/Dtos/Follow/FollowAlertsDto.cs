namespace web.Services.Dexcom.Dtos.Follow;

/// <summary>A follower's four alerts. Null = Dexcom's standard for that alert.</summary>
public sealed record FollowAlertsDto
{
    public FollowAlertDto? High { get; init; }

    public FollowAlertDto? Low { get; init; }

    /// <summary>Urgent low: the threshold is fixed (3.1 mmol/L) and cannot be set.</summary>
    public FollowAlertDto? UrgentLow { get; init; }

    /// <summary>No data: there is no threshold, the delay is minutes without data.</summary>
    public FollowAlertDto? NoData { get; init; }
}
