using web.Components.Ui;
using web.Data.Models;
using web.Managers.SchoolSchedules;
using web.Repositories.Households.Dtos;

namespace web.Components.School;

/// <summary>How a schedule is named and coloured – after the child it belongs to.</summary>
public static class ScheduleLook
{
    /// <summary>Shown if the family member has been removed under Indstillinger → Familien.</summary>
    public const string UnknownName = "Uden navn";

    public static FamilyMemberDto? Member(SchoolSchedule schedule, HouseholdDto household) => household.FindMember(schedule.MemberId);

    public static string Name(SchoolSchedule schedule, HouseholdDto household) => Member(schedule, household)?.Name ?? UnknownName;

    public static MemberColor Color(SchoolSchedule schedule, HouseholdDto household) => Member(schedule, household)?.Color ?? MemberColor.Stone;

    /// <summary>"Skema for Emma".</summary>
    public static string Title(SchoolSchedule schedule, HouseholdDto household) => $"Skema for {Name(schedule, household)}";

    /// <summary>In the same order as the family members – schedules without a member last.</summary>
    public static IReadOnlyList<SchoolSchedule> Ordered(IEnumerable<SchoolSchedule> schedules, HouseholdDto household)
    {
        var order = household.Members.Select((m, i) => (m.Id, i)).ToDictionary(x => x.Id, x => x.i);
        return [.. schedules.OrderBy(s => order.GetValueOrDefault(s.MemberId, int.MaxValue))];
    }

    /// <summary>The subject's colour as a CSS variable for <c>style="--st-color: …"</c>.</summary>
    public static string ColorVariable(SchoolSubject subject) => MemberColors.CssVariable(subject.Color);
}
