using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Storage;
using web.Repositories.SchoolSchedules.Dtos;

namespace web.Repositories.SchoolSchedules.Mappers;

/// <summary>The JSON columns are camelCase with enums as text – the same format as the old <c>skole/skemaer.json</c>.</summary>
public static class SchoolScheduleMapper
{
    /// <summary>Throws <see cref="JsonException"/> if a JSON column cannot be read.</summary>
    public static SchoolScheduleDto ToDto(this SchoolSchedule entity) => new()
    {
        Id = entity.Id,
        MemberId = entity.MemberId,
        Level = entity.Level,
        Grade = entity.Grade,
        ClassLetter = entity.ClassLetter,
        FeedUrl = entity.FeedUrl,
        Subjects = Read<SchoolSubjectDto>(entity.Subjects),
        Periods = Read<SchoolPeriodDto>(entity.Periods),
        Cells = Read<ScheduleCellDto>(entity.Cells),
        Adjustments = Read<LessonAdjustmentDto>(entity.Adjustments),
        Holidays = Read<SchoolHolidayDto>(entity.Holidays),
    };

    public static SchoolSchedule ToEntity(this SchoolScheduleDto dto, int position)
    {
        var entity = new SchoolSchedule { Id = dto.Id };
        dto.ApplyTo(entity, position);
        return entity;
    }

    public static void ApplyTo(this SchoolScheduleDto dto, SchoolSchedule entity, int position)
    {
        entity.MemberId = dto.MemberId;
        entity.Level = dto.Level;
        entity.Grade = dto.Grade;
        entity.ClassLetter = dto.ClassLetter;
        entity.Position = position;
        entity.FeedUrl = dto.FeedUrl;
        entity.Subjects = Write(dto.Subjects);
        entity.Periods = Write(dto.Periods);
        entity.Cells = Write(dto.Cells);
        entity.Adjustments = Write(dto.Adjustments);
        entity.Holidays = Write(dto.Holidays);
    }

    private static List<T> Read<T>(string json) => JsonSerializer.Deserialize<List<T>>(json, HubJson.Compact) ?? [];

    private static string Write<T>(IReadOnlyList<T> items) => JsonSerializer.Serialize(items, HubJson.Compact);
}
