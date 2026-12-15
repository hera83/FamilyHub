using System.Text.Json;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Storage;
using web.Repositories.RecipeBookSnapshots.Dtos;
using web.Repositories.RecipeBookSnapshots.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The local copy of the recipe book from <c>madplan/opskrifter.json</c>, so the meal plan shows its recipes at once after the update,
/// also without internet. The format is unchanged; only the time of the last fetch is stored in UTC.
/// </summary>
public class RecipeBookSnapshotImport(IRecipeBookSnapshotRepository snapshotRepository) : ILegacyDataImport
{
    public string Source => "madplan/opskrifter.json";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(Source);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await snapshotRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Opskriftsbogens kopi fandtes allerede");
        }

        RecipeBookSnapshotDto snapshot;
        await using (var stream = LegacyDataFolder.OpenRead(path))
        {
            snapshot = await JsonSerializer.DeserializeAsync<RecipeBookSnapshotDto>(stream, HubJson.Files, cancellationToken) ?? RecipeBookSnapshotDto.Empty;
        }

        await snapshotRepository.SaveAsync(snapshot with { LastSuccess = snapshot.LastSuccess?.ToUniversalTime() }, cancellationToken);
        return LegacyImportResult.Imported($"Opskrifter: {snapshot.Recipes.Count}, kategorier: {snapshot.Lookups.Categories.Count}");
    }
}
