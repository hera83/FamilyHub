using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.LegacyData.Interfaces;
using web.Infrastructure.Storage;
using web.Repositories.CalendarPreferences.Dtos;
using web.Repositories.CalendarPreferences.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>The family's choices per calendar (shown, family member, colour) from <c>kalender/kalendere.json</c>.</summary>
public class CalendarPreferencesImport(ICalendarPreferenceRepository preferenceRepository) : ILegacyDataImport
{
    public string Source => "kalender/kalendere.json";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(Source);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await preferenceRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Kalendervalgene fandtes allerede");
        }

        OldPreferencesFile old;
        await using (var stream = LegacyDataFolder.OpenRead(path))
        {
            old = await JsonSerializer.DeserializeAsync<OldPreferencesFile>(stream, HubJson.Files, cancellationToken) ?? new OldPreferencesFile();
        }

        var preferences = (old.Calendars ?? [])
            .OfType<OldPreference>()
            .Where(p => !string.IsNullOrWhiteSpace(p.CalendarId))
            .Select(p => new CalendarPreferenceDto
            {
                CalendarId = p.CalendarId!,
                Visible = p.Visible ?? true,
                MemberId = p.MemberId is { } id && id != Guid.Empty ? id : null,
                Color = ParseColor(p.Color)
            })
            .ToList();

        await preferenceRepository.SaveAsync(preferences, cancellationToken);
        return LegacyImportResult.Imported($"Kalendere: {preferences.Count}");
    }

    // The old file has the colour as text ("Rose"). Anything unknown or missing becomes Stone, the old default.
    private static MemberColor ParseColor(JsonElement color) => color.ValueKind switch
    {
        JsonValueKind.String when Enum.TryParse<MemberColor>(color.GetString(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) => parsed,
        JsonValueKind.Number when color.TryGetInt32(out var number) && Enum.IsDefined((MemberColor)number) => (MemberColor)number,
        _ => MemberColor.Stone
    };

    private sealed class OldPreferencesFile
    {
        public List<OldPreference?>? Calendars { get; set; }
    }

    private sealed class OldPreference
    {
        public string? CalendarId { get; set; }

        public bool? Visible { get; set; }

        public Guid? MemberId { get; set; }

        public JsonElement Color { get; set; }
    }
}
