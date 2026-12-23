namespace web.Data.Models;

/// <summary>
/// A file that belongs to a claim (<see cref="GlucoseClaim"/>), e.g. the filled claim form as a PDF. The file itself lies in
/// <c>app_files/GlucoseClaimFiles/&lt;guid&gt;.pdf</c> (files.md), and the row knows where. Only the repository of the same name writes
/// both, so there is never a file without a row or a row without a file. Personal data (the pump user's details): never logged, and
/// deleted with the claim.
/// </summary>
public class GlucoseClaimFile : EntityBase
{
    public const int MaxFileNameLength = 200;
    public const int MaxRelativePathLength = 200;
    public const int MaxContentTypeLength = 100;

    /// <summary>The claim (<see cref="GlucoseClaim.Id"/>). No foreign key (the project's deviation 22): the claim's manager deletes the files.</summary>
    public Guid ClaimId { get; set; }

    public GlucoseClaimFileKind Kind { get; set; }

    /// <summary>The name the file is shown and opened with, e.g. "Udfyldt blanket 2026-12-23.pdf".</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Where the file lies relative to <c>app_files/</c>, e.g. "GlucoseClaimFiles/3f2a….pdf". Never an absolute path.</summary>
    public string RelativePath { get; set; } = string.Empty;

    /// <summary>The MIME type, e.g. "application/pdf".</summary>
    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
}
