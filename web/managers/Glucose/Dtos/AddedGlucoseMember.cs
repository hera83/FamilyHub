namespace web.Managers.Glucose.Dtos;

/// <summary>The outcome of adding a family member: the member when it was added, and how many readings Dexcom gave for the last day.</summary>
public sealed record AddedGlucoseMember
{
    public required AddGlucoseMemberResult Result { get; init; }

    /// <summary>The new member. Null unless <see cref="Result"/> is <see cref="AddGlucoseMemberResult.Added"/>.</summary>
    public GlucoseMember? Member { get; init; }

    /// <summary>Readings from the last day that the API fetched from Dexcom. 0 can mean that sharing is off in the Dexcom app.</summary>
    public int ImportedReadings { get; init; }
}
