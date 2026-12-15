using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.Households.Dtos;

namespace web.Repositories.Households.Mappers;

public static class HouseholdMapper
{
    public static readonly Expression<Func<FamilyMember, FamilyMemberDto>> MemberToDtoExpression = x => new FamilyMemberDto
    {
        Id = x.Id,
        Name = x.Name,
        Color = x.Color
    };

    private static readonly Func<FamilyMember, FamilyMemberDto> CompiledMemberToDto = MemberToDtoExpression.Compile();

    public static FamilyMemberDto ToDto(this FamilyMember entity) => CompiledMemberToDto(entity);

    public static HouseholdDto ToDto(string? name, IEnumerable<FamilyMemberDto> members) => new()
    {
        Name = name ?? string.Empty,
        Members = [.. members]
    };

    public static FamilyMember ToEntity(this FamilyMemberDto dto, int position) => new()
    {
        // The id is kept: the calendar and the school refer to it.
        Id = dto.Id,
        Name = dto.Name,
        Color = dto.Color,
        Position = position
    };

    public static void ApplyTo(this FamilyMemberDto dto, FamilyMember entity, int position)
    {
        entity.Name = dto.Name;
        entity.Color = dto.Color;
        entity.Position = position;
    }
}
