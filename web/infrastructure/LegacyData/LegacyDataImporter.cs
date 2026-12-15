using System.Text.Json;
using System.Xml;
using Microsoft.Data.Sqlite;
using web.Infrastructure.LegacyData.Interfaces;
using web.Repositories.LegacyImports.Dtos;
using web.Repositories.LegacyImports.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// Moves the old data (JSON files, madplan.db and the keys) into app.db the first time the new version starts.
/// Runs in Program.cs after the migrations and seeds and before the app starts.
/// </summary>
public class LegacyDataImporter(
    LegacyDataFolder folder,
    IEnumerable<ILegacyDataImport> imports,
    ILegacyImportRepository legacyImportRepository,
    ILogger<LegacyDataImporter> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var done = (await legacyImportRepository.GetAllAsync(cancellationToken)).Select(x => x.Source).ToHashSet(StringComparer.Ordinal);
        foreach (var import in imports)
        {
            if (done.Contains(import.Source))
            {
                continue;
            }

            try
            {
                var result = await import.ImportAsync(folder, cancellationToken);
                if (result is null)
                {
                    continue;
                }

                await legacyImportRepository.CreateAsync(new CreateLegacyImportDto
                {
                    Source = import.Source,
                    Outcome = result.Outcome,
                    Summary = result.Summary
                }, cancellationToken);

                logger.LogInformation("Old data {Source}: {Outcome}, {Summary}", import.Source, result.Outcome, result.Summary);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // The app starts anyway. Without a receipt the source is tried again at the next start, when it is fixed.
                // A file that cannot be read is logged without the exception, whose message may quote the file's content.
                logger.LogWarning(IsUnreadableFile(ex) ? null : ex,
                    "Could not import old data {Source} from {Folder} ({ExceptionType}). It is tried again at the next start",
                    import.Source, folder.Root, ex.GetType().Name);
            }
        }
    }

    private static bool IsUnreadableFile(Exception ex) =>
        ex is JsonException or XmlException or FormatException or InvalidDataException or IOException or UnauthorizedAccessException or SqliteException;
}
