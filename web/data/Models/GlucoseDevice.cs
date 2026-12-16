namespace web.Data.Models;

/// <summary>
/// A sensor or an infusion set that a member of the glucose API uses, with how often it is changed and when it was changed last.
/// A row means the member uses it. The family's own data: nothing here comes from or goes to the glucose API.
/// </summary>
public class GlucoseDevice : EntityBase
{
    /// <summary>The member's id in the glucose API (like <see cref="GlucosePreference.ShownMemberIds"/>). No foreign key.</summary>
    public Guid MemberId { get; set; }

    public GlucoseDeviceKind Kind { get; set; }

    /// <summary>How many days it lasts, 1-30.</summary>
    public int IntervalDays { get; set; }

    /// <summary>When it was changed last (UTC), or null when no change has been registered yet.</summary>
    public DateTime? ChangedAt { get; set; }
}
