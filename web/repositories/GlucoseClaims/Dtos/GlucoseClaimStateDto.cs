using web.Data.Models;

namespace web.Repositories.GlucoseClaims.Dtos;

/// <summary>Where a claim is: its status, why the last try failed, the retries and what the form would send.</summary>
public sealed record GlucoseClaimStateDto
{
    /// <summary>A new claim, or one that was changed or is tried again: in the queue, as soon as possible.</summary>
    public static GlucoseClaimStateDto Queued { get; } = new();

    public GlucoseClaimStatus Status { get; init; } = GlucoseClaimStatus.Queued;

    /// <summary>Why the last try failed, or null.</summary>
    public GlucoseClaimProblem? Problem { get; init; }

    /// <summary>The failure in Danish (names fields, never values), or null.</summary>
    public string? ProblemMessage { get; init; }

    /// <summary>How many tries in a row failed because the form could not be reached, was too slow or the browser was missing.</summary>
    public int Attempts { get; init; }

    /// <summary>When to try again, or null for as soon as possible.</summary>
    public DateTimeOffset? NextAttemptAt { get; init; }

    /// <summary>When the form was filled, or null.</summary>
    public DateTimeOffset? FilledAt { get; init; }

    /// <summary>What the form would send, in the form's order. Empty until it is filled.</summary>
    public IReadOnlyList<GlucoseClaimFieldDto> FilledFields { get; init; } = [];
}
