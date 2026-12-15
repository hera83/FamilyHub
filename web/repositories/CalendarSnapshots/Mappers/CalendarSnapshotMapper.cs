using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Storage;
using web.Repositories.CalendarSnapshots.Dtos;

namespace web.Repositories.CalendarSnapshots.Mappers;

/// <summary>The copy is one JSON value (camelCase, enums as text), the same format as the old <c>kalender/cache.json</c>.</summary>
public static class CalendarSnapshotMapper
{
    /// <summary>Throws <see cref="JsonException"/> if the content cannot be read.</summary>
    public static CalendarSnapshotDto ToDto(this CalendarSnapshot entity) =>
        JsonSerializer.Deserialize<CalendarSnapshotDto>(entity.Content, HubJson.Compact) ?? CalendarSnapshotDto.Empty;

    public static CalendarSnapshot ToEntity(this CalendarSnapshotDto dto) => new() { Content = ToContent(dto) };

    public static void ApplyTo(this CalendarSnapshotDto dto, CalendarSnapshot entity) => entity.Content = ToContent(dto);

    private static string ToContent(CalendarSnapshotDto dto) => JsonSerializer.Serialize(dto, HubJson.Compact);
}
