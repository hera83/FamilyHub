namespace web.Managers.Glucose.Dtos;

/// <summary>
/// A follower or an invitation on a member's Dexcom account, as the glucose API lists it. The name is personal data: it is kept
/// in memory only, never stored or logged. E-mail addresses are never fetched.
/// </summary>
public sealed record GlucoseFollower
{
    /// <summary>The follower's name in the member's Dexcom app, e.g. Mormor.</summary>
    public required string Name { get; init; }

    public required GlucoseFollowerState State { get; init; }
}
