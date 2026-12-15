namespace web.Data.Models;

/// <summary>What the import did with an old file or folder.</summary>
public enum LegacyImportOutcome
{
    /// <summary>The data was moved into app.db.</summary>
    Imported,

    /// <summary>app.db already had data for the area, so nothing was moved or overwritten.</summary>
    Skipped
}
