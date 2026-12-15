using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Storage;
using web.Repositories.SchoolCalendarCaches.Dtos;

namespace web.Repositories.SchoolCalendarCaches.Mappers;

/// <summary>
/// The lessons and changes are JSON (camelCase), the same format as the old <c>skole/kalender/&lt;id&gt;.json</c>. The times
/// in them are written as they came from the school's calendar, without converting them.
/// </summary>
public static class SchoolCalendarCacheMapper
{
    /// <summary>Throws <see cref="JsonException"/> if a JSON column cannot be read.</summary>
    public static SchoolCalendarCacheDto ToDto(this SchoolCalendarCache entity) => new()
    {
        ScheduleId = entity.ScheduleId,
        FetchedAt = entity.FetchedAt,
        Source = entity.Source,
        Events = JsonSerializer.Deserialize<List<FeedEventDto>>(entity.Events, HubJson.Compact) ?? [],
        Changes = JsonSerializer.Deserialize<List<FeedChangeDto>>(entity.Changes, HubJson.Compact) ?? [],
    };

    public static SchoolCalendarCache ToEntity(this SchoolCalendarCacheDto dto)
    {
        var entity = new SchoolCalendarCache { ScheduleId = dto.ScheduleId };
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this SchoolCalendarCacheDto dto, SchoolCalendarCache entity)
    {
        entity.FetchedAt = dto.FetchedAt;
        entity.Source = dto.Source;
        entity.Events = JsonSerializer.Serialize(dto.Events, HubJson.Compact);
        entity.Changes = JsonSerializer.Serialize(dto.Changes, HubJson.Compact);
    }
}
