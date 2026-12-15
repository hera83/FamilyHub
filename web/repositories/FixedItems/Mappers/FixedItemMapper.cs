using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.FixedItems.Dtos;

namespace web.Repositories.FixedItems.Mappers;

public static class FixedItemMapper
{
    public static readonly Expression<Func<FixedItem, FixedItemDto>> ToDtoExpression = x => new FixedItemDto
    {
        Id = x.Id,
        Name = x.Name,
        Quantity = x.Quantity,
        Unit = x.Unit,
        Week = x.Week,
    };

    private static readonly Func<FixedItem, FixedItemDto> CompiledToDto = ToDtoExpression.Compile();

    public static FixedItemDto ToDto(this FixedItem entity) => CompiledToDto(entity);

    public static FixedItem ToEntity(this CreateFixedItemDto dto) => new()
    {
        Name = dto.Name,
        Quantity = dto.Quantity,
        Unit = dto.Unit,
        Week = dto.Week,
    };

    public static void ApplyTo(this UpdateFixedItemDto dto, FixedItem entity)
    {
        entity.Name = dto.Name;
        entity.Quantity = dto.Quantity;
        entity.Unit = dto.Unit;
        entity.Week = dto.Week;
    }
}
