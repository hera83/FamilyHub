namespace web.Repositories.GlucoseClaims.Dtos;

/// <summary>A claim over a member's sensor: what the family filled in (<see cref="Details"/>) and where it is (<see cref="State"/>).</summary>
public sealed record GlucoseClaimDto
{
    public Guid Id { get; init; }

    /// <summary>The member's id in the glucose API.</summary>
    public Guid MemberId { get; init; }

    /// <summary>The change the sensor was put in with (<c>GlucoseDeviceChanges</c>), or null when it is not known.</summary>
    public Guid? ChangeId { get; init; }

    /// <summary>When the claim was made.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    public GlucoseClaimDetailsDto Details { get; init; } = new();

    public GlucoseClaimStateDto State { get; init; } = GlucoseClaimStateDto.Queued;
}
