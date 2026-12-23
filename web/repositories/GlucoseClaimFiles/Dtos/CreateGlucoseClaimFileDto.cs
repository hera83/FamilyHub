using web.Data.Models;

namespace web.Repositories.GlucoseClaimFiles.Dtos;

/// <summary>A new file for a claim. The content comes as a stream next to it.</summary>
public sealed record CreateGlucoseClaimFileDto
{
    public Guid ClaimId { get; init; }

    public GlucoseClaimFileKind Kind { get; init; }

    /// <summary>The name the file is opened with. Never part of the path on disk.</summary>
    public string OriginalFileName { get; init; } = string.Empty;

    /// <summary>The MIME type. Only the types in <c>GlucoseClaimFileRepository.Extensions</c> are allowed.</summary>
    public string ContentType { get; init; } = string.Empty;
}
