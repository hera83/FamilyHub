using System.Text.Json;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Storage;
using web.Managers.SchoolSchedules.Rules;
using web.Repositories.SchoolSchedules.Dtos;
using web.Repositories.SchoolSchedules.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The children's timetables from <c>skole/skemaer.json</c>: the schedules, subjects and rows keep their ids, and hidden
/// lessons and notes keep their keys, so nothing on the school page changes. Must run after the household.
/// </summary>
public class SchoolSchedulesImport(ISchoolScheduleRepository scheduleRepository) : ILegacyDataImport
{
    public string Source => "skole/skemaer.json";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(Source);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await scheduleRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Skemaerne fandtes allerede");
        }

        OldSchoolFile? old;
        await using (var stream = LegacyDataFolder.OpenRead(path))
        {
            old = await JsonSerializer.DeserializeAsync<OldSchoolFile>(stream, HubJson.Files, cancellationToken);
        }

        // The same clean-up as every save (and as the old app did when it read the file).
        var schedules = ScheduleEdits.Normalized(old?.Schedules);
        await scheduleRepository.SaveAllAsync(schedules, cancellationToken);
        return LegacyImportResult.Imported($"Skemaer: {schedules.Count}");
    }

    private sealed class OldSchoolFile
    {
        public List<SchoolScheduleDto?>? Schedules { get; set; }
    }
}
