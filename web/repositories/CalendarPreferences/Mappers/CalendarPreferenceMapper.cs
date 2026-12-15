using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.CalendarPreferences.Dtos;

namespace web.Repositories.CalendarPreferences.Mappers;

public static class CalendarPreferenceMapper
{
    public static readonly Expression<Func<CalendarPreference, CalendarPreferenceDto>> ToDtoExpression = x => new CalendarPreferenceDto
    {
        CalendarId = x.CalendarId,
        Visible = x.Visible,
        MemberId = x.MemberId,
        Color = x.Color
    };

    private static readonly Func<CalendarPreference, CalendarPreferenceDto> CompiledToDto = ToDtoExpression.Compile();

    public static CalendarPreferenceDto ToDto(this CalendarPreference entity) => CompiledToDto(entity);

    public static CalendarPreference ToEntity(this CalendarPreferenceDto dto)
    {
        var entity = new CalendarPreference { CalendarId = dto.CalendarId };
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this CalendarPreferenceDto dto, CalendarPreference entity)
    {
        entity.Visible = dto.Visible;
        entity.MemberId = dto.MemberId;
        entity.Color = dto.Color;
    }
}
