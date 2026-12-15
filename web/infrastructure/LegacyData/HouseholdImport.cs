using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Storage;
using web.Managers.Households.Rules;
using web.Repositories.Households.Dtos;
using web.Repositories.Households.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>The household (name and members) from <c>household.json</c>. The members keep their ids, which the calendar and the school use.</summary>
public class HouseholdImport(IHouseholdRepository householdRepository) : ILegacyDataImport
{
    public string Source => "household.json";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(Source);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await householdRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Husstanden fandtes allerede");
        }

        OldHousehold old;
        await using (var stream = LegacyDataFolder.OpenRead(path))
        {
            old = await JsonSerializer.DeserializeAsync<OldHousehold>(stream, HubJson.Files, cancellationToken) ?? new OldHousehold();
        }

        // The same clean-up as every save: blanks, duplicates and unknown colours.
        var household = HouseholdRules.Normalize(new HouseholdDto
        {
            Name = old.Name ?? string.Empty,
            Members = [.. (old.Members ?? []).OfType<OldMember>().Select(m => new FamilyMemberDto
            {
                // A member without an id gets a new one, as the old app did when it read the file.
                Id = m.Id == Guid.Empty ? Guid.CreateVersion7() : m.Id,
                Name = m.Name ?? string.Empty,
                Color = ParseColor(m.Color)
            })]
        });

        await householdRepository.SaveAsync(household, cancellationToken);
        return LegacyImportResult.Imported($"Medlemmer: {household.Members.Count}");
    }

    // The old file has the colour as text ("Rose"). Anything unknown becomes the first colour, as before.
    private static MemberColor ParseColor(JsonElement color) => color.ValueKind switch
    {
        JsonValueKind.String when Enum.TryParse<MemberColor>(color.GetString(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) => parsed,
        JsonValueKind.Number when color.TryGetInt32(out var number) && Enum.IsDefined((MemberColor)number) => (MemberColor)number,
        _ => MemberColor.Sage
    };

    private sealed class OldHousehold
    {
        public string? Name { get; set; }

        public List<OldMember?>? Members { get; set; }
    }

    private sealed class OldMember
    {
        public Guid Id { get; set; }

        public string? Name { get; set; }

        public JsonElement Color { get; set; }
    }
}
