namespace web.Infrastructure.LegacyData.Interfaces;

/// <summary>
/// Moves one old file or folder into app.db. <see cref="LegacyDataImporter"/> runs every import at start-up in the order
/// they are registered in Program.cs and writes the receipt afterwards.
/// </summary>
public interface ILegacyDataImport
{
    /// <summary>The old file or folder, relative to the old data folder, e.g. <c>keys</c> or <c>household.json</c>. The receipt's name.</summary>
    string Source { get; }

    /// <summary>
    /// Moves the data in one save through the area's repository. Returns <see cref="LegacyImportResult.Skipped"/> when app.db already
    /// has data for the area (nothing is overwritten), and null when the old source does not exist (no receipt, so it is tried again
    /// at the next start). Reads the old folder only.
    /// </summary>
    Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken);
}
