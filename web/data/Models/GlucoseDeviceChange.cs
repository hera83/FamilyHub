namespace web.Data.Models;

/// <summary>
/// One registered change of a member's sensor or infusion set ("Skiftet"), with what the box says about the new one: REF, LOT
/// and the manufacturing and expiry dates. Kept when the next one comes in, so a sensor that failed early can be claimed with
/// what was on its box. The family's own data: nothing here comes from or goes to the glucose API.
/// </summary>
public class GlucoseDeviceChange : EntityBase
{
    public const int MaxReferenceLength = 40;

    /// <summary>The member's id in the glucose API (like <see cref="GlucoseDevice.MemberId"/>). No foreign key.</summary>
    public Guid MemberId { get; set; }

    public GlucoseDeviceKind Kind { get; set; }

    /// <summary>When it was changed (UTC): the new one came in.</summary>
    public DateTime ChangedAt { get; set; }

    /// <summary>"REF" on the box (the product number, e.g. "STS-GS-003"), upper case. Null when not filled in.</summary>
    public string? Reference { get; set; }

    /// <summary>"LOT" on the box (the batch number). Null when not filled in.</summary>
    public long? Lot { get; set; }

    /// <summary>"Fremstillet": the day it was made. Null when not filled in.</summary>
    public DateOnly? ManufacturedOn { get; set; }

    /// <summary>"Holdbarhed": the last day it may be used. Null when not filled in.</summary>
    public DateOnly? ExpiresOn { get; set; }
}
