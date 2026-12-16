using System.Globalization;
using web.Components.Ui;
using web.Extensions;
using web.Managers.Glucose.Dtos;
using web.Repositories.Households.Dtos;
using MemberColor = web.Data.Models.MemberColor;

namespace web.Components.Dexcom;

/// <summary>How a level is shown – the same on the Dexcom page and the home screen card. Pure functions – unit-tested.</summary>
public static class GlucoseLook
{
    /// <summary>The CSS modifier: "low", "in-range", "high" – "missing" when there is no current reading.</summary>
    public static string CssName(GlucoseLevel? level) => level switch
    {
        GlucoseLevel.Low => "low",
        GlucoseLevel.High => "high",
        GlucoseLevel.InRange => "in-range",
        _ => "missing",
    };

    /// <summary>The icon next to "Lav", "Høj" and "I målområdet" – so colour never stands alone.</summary>
    public static IconName Icon(GlucoseLevel level) => level switch
    {
        GlucoseLevel.Low => IconName.AlertCircle,
        GlucoseLevel.High => IconName.AlertTriangle,
        _ => IconName.CheckCircle,
    };

    /// <summary>
    /// The colour of the household member with the same name (case and spaces ignored), so a tab looks like the school's
    /// and the calendar's for the same person. A name the household does not have gets the neutral colour.
    /// </summary>
    public static MemberColor Color(GlucoseMember member, HouseholdDto household) =>
        household.Members.FirstOrDefault(m => string.Compare(m.Name.Trim(), member.Name.Trim(), DanishFormatHelper.Culture, CompareOptions.IgnoreCase) == 0)?.Color
        ?? MemberColor.Stone;

    /// <summary>
    /// The first name ("Emma" for "Emma Hansen") – the small name on the screen saver's ring. The whole name when another
    /// of <paramref name="members"/> has the same first name (case ignored), so two rings never carry the same name.
    /// </summary>
    public static string ShortName(GlucoseMember member, IEnumerable<GlucoseMember> members)
    {
        var first = FirstName(member.Name);
        return members.Any(m => m.Id != member.Id &&
                                string.Compare(FirstName(m.Name), first, DanishFormatHelper.Culture, CompareOptions.IgnoreCase) == 0)
            ? member.Name.Trim()
            : first;
    }

    private static string FirstName(string name) =>
        name.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) is [var first, ..] ? first : string.Empty;
}
