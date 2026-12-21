using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.MealPlanAiPreferences.Dtos;

namespace web.Repositories.MealPlanAiPreferences.Mappers;

public static class MealPlanAiPreferenceMapper
{
    public static readonly Expression<Func<MealPlanAiPreference, MealPlanAiPreferenceDto>> ToDtoExpression = x => new MealPlanAiPreferenceDto
    {
        AutoSuggest = x.AutoSuggest,
        Wish = x.Wish,
        ReuseCount = x.ReuseCount,
        AutoPlannedThrough = x.AutoPlannedThrough,
        LastAutoRun = x.LastAutoRun,
    };

    private static readonly Func<MealPlanAiPreference, MealPlanAiPreferenceDto> CompiledToDto = ToDtoExpression.Compile();

    public static MealPlanAiPreferenceDto ToDto(this MealPlanAiPreference entity) => CompiledToDto(entity);

    public static MealPlanAiPreference ToEntity(this MealPlanAiPreferenceDto dto)
    {
        var entity = new MealPlanAiPreference();
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this MealPlanAiPreferenceDto dto, MealPlanAiPreference entity)
    {
        entity.AutoSuggest = dto.AutoSuggest;
        entity.Wish = dto.Wish;
        entity.ReuseCount = dto.ReuseCount;
        entity.AutoPlannedThrough = dto.AutoPlannedThrough;
        entity.LastAutoRun = dto.LastAutoRun;
    }
}
