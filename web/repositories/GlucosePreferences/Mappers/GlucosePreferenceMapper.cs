using web.Data.Models;
using web.Repositories.GlucosePreferences.Dtos;

namespace web.Repositories.GlucosePreferences.Mappers;

public static class GlucosePreferenceMapper
{
    // ShownMemberIds is one text column ("id;id"), so the row is mapped in memory and not projected in SQL.
    public static GlucosePreferenceDto ToDto(this GlucosePreference entity) => new()
    {
        LowMmolL = entity.LowMmolL,
        HighMmolL = entity.HighMmolL,
        ChartHours = entity.ChartHours,
        ShownMemberIds = ParseMemberIds(entity.ShownMemberIds),
    };

    public static GlucosePreference ToEntity(this GlucosePreferenceDto dto)
    {
        var entity = new GlucosePreference();
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this GlucosePreferenceDto dto, GlucosePreference entity)
    {
        entity.LowMmolL = dto.LowMmolL;
        entity.HighMmolL = dto.HighMmolL;
        entity.ChartHours = dto.ChartHours;
        entity.ShownMemberIds = FormatMemberIds(dto.ShownMemberIds);
    }

    /// <summary>"id;id" → the ids. Null stays null (not chosen yet); text that is not an id is left out.</summary>
    public static IReadOnlyList<Guid>? ParseMemberIds(string? text) => text is null
        ? null
        : [.. text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct()];

    /// <summary>The ids as "id;id", or null when the family has not chosen yet.</summary>
    public static string? FormatMemberIds(IEnumerable<Guid>? ids) => ids is null ? null : string.Join(';', ids.Distinct().Select(id => id.ToString("D")));
}
