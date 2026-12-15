using web.Data.Models;

namespace web.Infrastructure.LegacyData;

/// <summary>What one import did. <see cref="Summary"/> holds counts only, never personal data or secrets.</summary>
public sealed record LegacyImportResult(LegacyImportOutcome Outcome, string Summary)
{
    public static LegacyImportResult Imported(string summary) => new(LegacyImportOutcome.Imported, summary);

    /// <summary>app.db already has data for the area, so nothing was moved or overwritten.</summary>
    public static LegacyImportResult Skipped(string summary) => new(LegacyImportOutcome.Skipped, summary);
}
