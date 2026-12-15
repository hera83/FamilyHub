namespace web.Services.Dexcom.Dtos.Keys;

/// <summary><c>PUT /api/Keys/Update/{id}</c>: the key's new details. Every field is overwritten, so read the key first.</summary>
public sealed record UpdateKeysRequestDto
{
    public string Name { get; init; } = string.Empty;

    public string? ContactName { get; init; }

    public string? ContactNote { get; init; }

    /// <summary>When the key stops working, or null for never.</summary>
    public DateTimeOffset? ExpiresAtUtc { get; init; }

    /// <summary>Whether the key works. False turns it off without deleting it.</summary>
    public bool IsActive { get; init; } = true;
}
