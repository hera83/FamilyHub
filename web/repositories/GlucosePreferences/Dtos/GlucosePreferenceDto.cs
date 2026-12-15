namespace web.Repositories.GlucosePreferences.Dtos;

/// <summary>The family's glucose settings as stored. <c>GlucoseManager</c> keeps them within the limits before they are saved.</summary>
public sealed record GlucosePreferenceDto
{
    public decimal LowMmolL { get; init; }

    public decimal HighMmolL { get; init; }

    public int ChartHours { get; init; }

    /// <summary>The glucose API's ids of the family members shown. Null = not chosen yet (every member); empty = none.</summary>
    public IReadOnlyList<Guid>? ShownMemberIds { get; init; }
}
