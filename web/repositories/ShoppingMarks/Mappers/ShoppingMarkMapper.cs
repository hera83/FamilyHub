using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.ShoppingMarks.Dtos;

namespace web.Repositories.ShoppingMarks.Mappers;

public static class ShoppingMarkMapper
{
    public static readonly Expression<Func<ShoppingMark, ShoppingMarkDto>> ToDtoExpression = x => new ShoppingMarkDto(x.Week, x.Key, x.Marks);

    public static ShoppingMark ToEntity(this ShoppingMarkDto dto) => new()
    {
        Week = dto.Week,
        Key = dto.Key,
        Marks = dto.Marks,
    };
}
