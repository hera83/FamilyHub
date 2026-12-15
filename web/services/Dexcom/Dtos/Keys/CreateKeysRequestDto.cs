namespace web.Services.Dexcom.Dtos.Keys;

/// <summary><c>POST /api/Keys/Create</c>: a new standard key. A standard key is a family, and its name is the family's name.</summary>
public sealed record CreateKeysRequestDto
{
    public string Name { get; init; } = string.Empty;

    public string? ContactName { get; init; }

    public string? ContactNote { get; init; }

    /// <summary>When the key stops working, or null for never. An offset is converted to UTC by the API.</summary>
    public DateTimeOffset? ExpiresAtUtc { get; init; }
}
