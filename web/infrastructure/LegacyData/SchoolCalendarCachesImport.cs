using System.Text.Json;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Storage;
using web.Repositories.SchoolCalendarCaches.Dtos;
using web.Repositories.SchoolCalendarCaches.Interfaces;
using web.Repositories.SchoolSchedules.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The fetched school calendars from <c>skole/kalender/&lt;schedule id&gt;.json</c>, with the changes nobody has marked as seen,
/// so the timetable shows them at once after the update. The lessons keep the times they were fetched with. Must run after
/// the schedules: only calendars of schedules in app.db are moved. A file that cannot be read is left out with a warning
/// (its lessons are fetched again within minutes), and the rest are moved.
/// </summary>
public class SchoolCalendarCachesImport(
    ISchoolCalendarCacheRepository cacheRepository,
    ISchoolScheduleRepository scheduleRepository,
    ILogger<SchoolCalendarCachesImport> logger) : ILegacyDataImport
{
    public string Source => "skole/kalender";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var directory = folder.GetPath(Source);
        var files = Directory.Exists(directory) ? Directory.GetFiles(directory, "*.json") : [];
        if (files.Length == 0)
        {
            return null;
        }

        if (await cacheRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Skolekalenderne fandtes allerede");
        }

        var schedules = (await scheduleRepository.GetAllAsync(cancellationToken)).Select(s => s.Id).ToHashSet();
        int moved = 0, lessons = 0, unreadable = 0;
        foreach (var file in files.Order(StringComparer.Ordinal))
        {
            // The file name is the schedule's id ("N" format) – it holds no private data, so it may be logged.
            var name = Path.GetFileNameWithoutExtension(file);
            if (!Guid.TryParseExact(name, "N", out var scheduleId) || !schedules.Contains(scheduleId))
            {
                continue;
            }

            OldCache? old;
            try
            {
                await using var stream = LegacyDataFolder.OpenRead(file);
                old = await JsonSerializer.DeserializeAsync<OldCache>(stream, HubJson.Files, cancellationToken);
            }
            catch (JsonException ex)
            {
                // Never the content: the lessons and their descriptions are the family's.
                logger.LogWarning("Old school calendar {File} could not be read and is left out: {Error}", Path.GetFileName(file), ex.GetType().Name);
                unreadable++;
                continue;
            }

            if (old is null)
            {
                continue;
            }

            var cache = new SchoolCalendarCacheDto
            {
                ScheduleId = scheduleId,
                FetchedAt = old.FetchedAt.UtcDateTime,
                Events = old.Events ?? [],
                Changes = old.Changes ?? [],
                Source = old.Source,
            };
            await cacheRepository.SaveAsync(cache, cancellationToken);
            moved++;
            lessons += cache.Events.Count;
        }

        return LegacyImportResult.Imported($"Skolekalendere: {moved}, timer: {lessons}" + (unreadable > 0 ? $", ulæselige: {unreadable}" : ""));
    }

    private sealed class OldCache
    {
        public DateTimeOffset FetchedAt { get; set; }

        public List<FeedEventDto>? Events { get; set; }

        public List<FeedChangeDto>? Changes { get; set; }

        public string? Source { get; set; }
    }
}
