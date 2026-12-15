namespace web.Services.Dexcom.Dtos.Family;

/// <summary><c>PUT /api/Family/UpdateLogin/{id}</c>: the member after the new login and how many missing readings were fetched.</summary>
public sealed record UpdateLoginFamilyResponseDto
{
    /// <summary>The member's id. Used as <c>id</c> and <c>familyMemberId</c> in the other calls.</summary>
    public Guid Id { get; init; }

    /// <summary>The member's name in the family, e.g. Emma. Unique in the family (case ignored).</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The Dexcom user name, e-mail or phone number, or null when the stored login cannot be read. Personal data.</summary>
    public string? AccountName { get; init; }

    /// <summary><c>Active</c> (readings are fetched from Dexcom) or <c>Passive</c> (Dexcom refuses the login, and no new readings arrive).</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Why the member is passive: <c>InvalidCredentials</c>, <c>AccountLocked</c> or <c>CredentialsUnreadable</c>. Null when active.</summary>
    public string? StatusReason { get; init; }

    /// <summary>When <see cref="Status"/> last changed (UTC).</summary>
    public DateTimeOffset StatusChangedAtUtc { get; init; }

    /// <summary>The newest stored reading (UTC), or null when there are none.</summary>
    public DateTimeOffset? LastReadingAtUtc { get; init; }

    /// <summary>The last successful fetch from Dexcom (UTC), or null.</summary>
    public DateTimeOffset? LastSyncAtUtc { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    /// <summary>Missing readings from the last day that were fetched from Dexcom after the login. 0 can mean nothing was missing, or that sharing is off.</summary>
    public int ImportedReadings { get; init; }
}
