using web.Data.Models;

namespace web.Repositories.LegacyImports.Dtos;

/// <summary>Receipt for one old file or folder.</summary>
public class LegacyImportDto
{
    public Guid Id { get; set; }

    /// <summary>The old file or folder, relative to the old data folder, e.g. <c>keys</c>.</summary>
    public string Source { get; set; } = string.Empty;

    public LegacyImportOutcome Outcome { get; set; }

    /// <summary>Counts only, e.g. "3 nøgler flyttet".</summary>
    public string Summary { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
