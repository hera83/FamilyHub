using web.Managers.Glucose.Dtos;
using web.Services.Dexcom.Dtos.Family;

namespace web.Managers.Glucose.Rules;

/// <summary>Translation from the glucose API's answers to the app's readings, and the choice of member. Pure functions – unit-tested.</summary>
public static class DexcomMapping
{
    /// <summary>The member status for a member whose Dexcom login is refused.</summary>
    public const string PassiveStatus = "Passive";

    /// <summary>
    /// The member the app shows: the one named in <c>Dexcom:MemberName</c> (case and spaces at the ends ignored), or the family's
    /// only member when no name is set. Otherwise null and the reason.
    /// </summary>
    public static (GetAllFamilyResponseDto? Member, GlucoseProblem Problem) ChooseMember(
        IReadOnlyList<GetAllFamilyResponseDto> members, string? configuredName)
    {
        if (members.Count == 0)
        {
            return (null, GlucoseProblem.NoMembers);
        }

        var name = configuredName?.Trim();
        if (!string.IsNullOrEmpty(name))
        {
            var match = members.FirstOrDefault(m => string.Equals(m.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));
            return match is null ? (null, GlucoseProblem.MemberNotFound) : (match, GlucoseProblem.None);
        }

        return members.Count == 1 ? (members[0], GlucoseProblem.None) : (null, GlucoseProblem.MemberNotChosen);
    }

    /// <summary>Dexcom refuses the member's login, so no new readings arrive until the login is updated.</summary>
    public static bool IsPassive(GetAllFamilyResponseDto member) =>
        string.Equals(member.Status.Trim(), PassiveStatus, StringComparison.OrdinalIgnoreCase);

    /// <summary>The readings, oldest first. A reading without time or value is skipped rather than failing the whole period.</summary>
    public static IReadOnlyList<GlucoseReading> ToReadings(GetValuesFamilyResponseDto response) =>
        [.. (response.Items ?? []).Select(ToReading).OfType<GlucoseReading>().OrderBy(r => r.Time)];

    /// <summary>A reading, or null when the time or the value is missing.</summary>
    public static GlucoseReading? ToReading(GlucoseValueDto? dto) =>
        dto is { TimestampUtc: { } time, Value: { } value } && double.IsFinite(value)
            ? new GlucoseReading { Time = time, MmolL = value, Trend = ToTrend(dto.Trend) }
            : null;

    /// <summary>Dexcom's trend name ("FortyFiveDown"), case ignored. Numbers and unknown names (also "None") are <see cref="GlucoseTrend.Unknown"/>.</summary>
    public static GlucoseTrend ToTrend(string? trend) =>
        Enum.TryParse<GlucoseTrend>(trend?.Trim(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) && !int.TryParse(trend, out _)
            ? parsed
            : GlucoseTrend.Unknown;
}
