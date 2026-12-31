using web.Data.Models;

namespace web.Repositories.GlucoseClaims.Dtos;

/// <summary>Where a claim is: its status, why the last try failed, the retries, what the form would send and, when it is sent, the form's answer.</summary>
public sealed record GlucoseClaimStateDto
{
    /// <summary>A new claim, or one that was changed or is tried again: in the queue, as soon as possible.</summary>
    public static GlucoseClaimStateDto Queued { get; } = new();

    public GlucoseClaimStatus Status { get; init; } = GlucoseClaimStatus.Queued;

    /// <summary>"Reklamér" was the yes to send it: it goes on to be sent by itself when the form is filled. False when the family must press "Send".</summary>
    public bool SendWhenFilled { get; init; }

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

    /// <summary>When it was sent, or tried when nobody knows whether it was received. Null until then.</summary>
    public DateTimeOffset? SentAt { get; init; }

    /// <summary>The id or case number in the form's answer, or null when it had none.</summary>
    public string? ReceiptReference { get; init; }

    /// <summary>The form's own id for the sending, or null.</summary>
    public string? ReceiptRequestId { get; init; }

    /// <summary>The text the form showed after »Send«, or null.</summary>
    public string? ReceiptText { get; init; }

    /// <summary>The form's answer as it came (shortened), or null.</summary>
    public string? ReceiptResponse { get; init; }
}
