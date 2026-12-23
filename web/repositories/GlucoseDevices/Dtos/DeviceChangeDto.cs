namespace web.Repositories.GlucoseDevices.Dtos;

/// <summary>One registered change of a member's device: its id, when it was changed and what the box said (empty when nothing).</summary>
public sealed record DeviceChangeDto
{
    public Guid Id { get; init; }

    public DateTimeOffset ChangedAt { get; init; }

    public DeviceProductDto Product { get; init; } = new();
}
