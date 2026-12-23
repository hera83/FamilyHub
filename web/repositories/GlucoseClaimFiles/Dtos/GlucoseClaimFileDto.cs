using web.Data.Models;

namespace web.Repositories.GlucoseClaimFiles.Dtos;

/// <summary>A file that belongs to a claim, without where it lies (only the repository knows that).</summary>
public sealed record GlucoseClaimFileDto
{
    public Guid Id { get; init; }

    /// <summary>The claim the file belongs to.</summary>
    public Guid ClaimId { get; init; }

    public GlucoseClaimFileKind Kind { get; init; }

    /// <summary>The name the file is opened with, e.g. "Udfyldt blanket 2026-12-23.pdf".</summary>
    public string OriginalFileName { get; init; } = string.Empty;

    /// <summary>The MIME type, e.g. "application/pdf".</summary>
    public string ContentType { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    /// <summary>When the file was saved (UTC).</summary>
    public DateTimeOffset CreatedAt { get; init; }
}
