using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.MealPlanPreferences.Dtos;

namespace web.Repositories.MealPlanPreferences.Mappers;

public static class MealPlanPreferenceMapper
{
    public static readonly Expression<Func<MealPlanPreference, MealPlanPreferenceDto>> ToDtoExpression = x => new MealPlanPreferenceDto
    {
        Servings = x.Servings,
    };

    private static readonly Func<MealPlanPreference, MealPlanPreferenceDto> CompiledToDto = ToDtoExpression.Compile();

    public static MealPlanPreferenceDto ToDto(this MealPlanPreference entity) => CompiledToDto(entity);

    public static MealPlanPreference ToEntity(this MealPlanPreferenceDto dto)
    {
        var entity = new MealPlanPreference();
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this MealPlanPreferenceDto dto, MealPlanPreference entity) => entity.Servings = dto.Servings;
}
