namespace web.Repositories.GlucoseDevices.Dtos;

/// <summary>
/// What the box of a sensor says: REF, LOT and the manufacturing and expiry dates. Every field may be empty.
/// <c>GlucoseDeviceManager</c> cleans it (<c>Rules/GlucoseDeviceProducts</c>) before it is saved.
/// </summary>
public sealed record DeviceProductDto
{
    /// <summary>"REF": the product number, e.g. "STS-GS-003".</summary>
    public string? Reference { get; init; }

    /// <summary>"LOT": the batch number.</summary>
    public long? Lot { get; init; }

    /// <summary>"Fremstillet": the day it was made.</summary>
    public DateOnly? ManufacturedOn { get; init; }

    /// <summary>"Holdbarhed": the last day it may be used.</summary>
    public DateOnly? ExpiresOn { get; init; }

    /// <summary>Nothing is filled in.</summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(Reference) && Lot is null && ManufacturedOn is null && ExpiresOn is null;
}
