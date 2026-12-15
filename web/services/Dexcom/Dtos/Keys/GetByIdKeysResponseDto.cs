namespace web.Services.Dexcom.Dtos.Keys;

/// <summary><c>GET /api/Keys/GetById/{id}</c>: one API key. The raw value is never shown.</summary>
public sealed record GetByIdKeysResponseDto
{
    public Guid Id { get; init; }

    /// <summary>The key's name. For a standard key it is the family's name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The key's first 12 characters, so it can be recognised.</summary>
    public string KeyPreview { get; init; } = string.Empty;

    /// <summary>Whether the key works. False turns it off without deleting it.</summary>
    public bool IsActive { get; init; }

    public string? ContactName { get; init; }

    public string? ContactNote { get; init; }

    /// <summary>When the key stops working (UTC), or null for never.</summary>
    public DateTimeOffset? ExpiresAtUtc { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    /// <summary>When the key last got a new value with Keys/Rollover (UTC), or null.</summary>
    public DateTimeOffset? RolledOverAtUtc { get; init; }
}
