using web.Data.Models;

namespace web.Repositories.LegacyImports.Dtos;

public class CreateLegacyImportDto
{
    public string Source { get; set; } = string.Empty;

    public LegacyImportOutcome Outcome { get; set; }

    /// <summary>Counts only. Never personal data or secrets.</summary>
    public string Summary { get; set; } = string.Empty;
}
