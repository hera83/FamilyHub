using System.Text.Json;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Storage;
using web.Managers.Glucose.Dtos;
using web.Managers.Glucose.Rules;
using web.Repositories.GlucosePreferences.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The family's glucose settings (target range and graph) from <c>dexcom/indstillinger.json</c>. Values outside the limits are corrected
/// as the old app did when it read the file. The readings were never stored, so there is nothing else to move.
/// </summary>
public class GlucosePreferencesImport(IGlucosePreferenceRepository preferenceRepository) : ILegacyDataImport
{
    public string Source => "dexcom/indstillinger.json";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(Source);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await preferenceRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Indstillingerne for blodsukker fandtes allerede");
        }

        GlucoseSettings settings;
        await using (var stream = LegacyDataFolder.OpenRead(path))
        {
            // The old file is the settings themselves (camelCase); a missing value keeps the standard.
            settings = (await JsonSerializer.DeserializeAsync<GlucoseSettings>(stream, HubJson.Files, cancellationToken) ?? new GlucoseSettings()).Normalized();
        }

        await preferenceRepository.SaveAsync(settings.ToPreferenceDto(), cancellationToken);
        return LegacyImportResult.Imported("Indstillinger: 1");
    }
}
