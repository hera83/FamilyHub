using System.Text.Json;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Storage;
using web.Repositories.CalendarSnapshots.Dtos;
using web.Repositories.CalendarSnapshots.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The local copy of the calendars and events from <c>kalender/cache.json</c>, so the calendar is shown at once after the update,
/// also without internet. The format is unchanged.
/// </summary>
public class CalendarSnapshotImport(ICalendarSnapshotRepository snapshotRepository) : ILegacyDataImport
{
    public string Source => "kalender/cache.json";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(Source);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await snapshotRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Kalenderens kopi fandtes allerede");
        }

        CalendarSnapshotDto snapshot;
        await using (var stream = LegacyDataFolder.OpenRead(path))
        {
            snapshot = await JsonSerializer.DeserializeAsync<CalendarSnapshotDto>(stream, HubJson.Files, cancellationToken) ?? CalendarSnapshotDto.Empty;
        }

        await snapshotRepository.SaveAsync(snapshot, cancellationToken);
        return LegacyImportResult.Imported($"Kalendere: {snapshot.Sources.Count}, aftaler: {snapshot.Events.Count}");
    }
}
