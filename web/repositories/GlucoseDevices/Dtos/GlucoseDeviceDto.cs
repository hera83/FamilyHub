using web.Data.Models;

namespace web.Repositories.GlucoseDevices.Dtos;

/// <summary>A sensor or an infusion set one member uses. <c>GlucoseDeviceManager</c> keeps the interval within the limits.</summary>
public sealed record GlucoseDeviceDto
{
    /// <summary>The member's id in the glucose API.</summary>
    public Guid MemberId { get; init; }

    public GlucoseDeviceKind Kind { get; init; }

    /// <summary>How many days it lasts.</summary>
    public int IntervalDays { get; init; }

    /// <summary>When it was changed last, or null when no change has been registered yet.</summary>
    public DateTimeOffset? ChangedAt { get; init; }
}
