namespace web.Managers.Glucose.Dtos;

/// <summary>A family member in the glucose API: shown on the settings page, and as a tab when the family has chosen to show it.</summary>
public sealed record GlucoseMember
{
    /// <summary>The glucose API's id. The family's choice of members is stored by it.</summary>
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Dexcom refuses the member's login (the member is passive): its stored readings are shown, but no new ones arrive.</summary>
    public bool LoginRejected { get; init; }
}
