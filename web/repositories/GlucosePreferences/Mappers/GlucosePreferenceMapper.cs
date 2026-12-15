using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.GlucosePreferences.Dtos;

namespace web.Repositories.GlucosePreferences.Mappers;

public static class GlucosePreferenceMapper
{
    public static readonly Expression<Func<GlucosePreference, GlucosePreferenceDto>> ToDtoExpression = x => new GlucosePreferenceDto
    {
        LowMmolL = x.LowMmolL,
        HighMmolL = x.HighMmolL,
        ChartHours = x.ChartHours,
    };

    private static readonly Func<GlucosePreference, GlucosePreferenceDto> CompiledToDto = ToDtoExpression.Compile();

    public static GlucosePreferenceDto ToDto(this GlucosePreference entity) => CompiledToDto(entity);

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
    }
}
