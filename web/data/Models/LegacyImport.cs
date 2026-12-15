namespace web.Data.Models;

/// <summary>Receipt for one old file or folder that the import has dealt with (infrastructure/LegacyData). One row per source.</summary>
public class LegacyImport : EntityBase
{
    /// <summary>The old file or folder, relative to the old data folder, e.g. <c>keys</c> or <c>household.json</c>.</summary>
    public string Source { get; set; } = string.Empty;

    public LegacyImportOutcome Outcome { get; set; }

    /// <summary>Counts only, e.g. "3 nøgler flyttet". Never personal data or secrets.</summary>
    public string Summary { get; set; } = string.Empty;
}
