using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.Dinners.Dtos;

namespace web.Repositories.Dinners.Mappers;

public static class DinnerMapper
{
    public static readonly Expression<Func<Dinner, DinnerDto>> ToDtoExpression = x => new DinnerDto(x.Date, x.Course, x.RecipeId, x.Title);

    private static readonly Func<Dinner, DinnerDto> CompiledToDto = ToDtoExpression.Compile();

    public static DinnerDto ToDto(this Dinner entity) => CompiledToDto(entity);

    public static Dinner ToEntity(this DinnerDto dto) => new()
    {
        Date = dto.Date,
        Course = dto.Course,
        RecipeId = dto.RecipeId,
        Title = dto.Title,
    };

    /// <summary>The dish on the row's date and course. Date and course are the row's key and stay.</summary>
    public static void ApplyTo(this DinnerDto dto, Dinner entity)
    {
        entity.RecipeId = dto.RecipeId;
        entity.Title = dto.Title;
    }
}
