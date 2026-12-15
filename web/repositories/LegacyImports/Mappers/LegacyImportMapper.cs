using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.LegacyImports.Dtos;

namespace web.Repositories.LegacyImports.Mappers;

public static class LegacyImportMapper
{
    public static readonly Expression<Func<LegacyImport, LegacyImportDto>> ToDtoExpression = x => new LegacyImportDto
    {
        Id = x.Id,
        Source = x.Source,
        Outcome = x.Outcome,
        Summary = x.Summary,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<LegacyImport, LegacyImportDto> CompiledToDto = ToDtoExpression.Compile();

    public static LegacyImportDto ToDto(this LegacyImport entity) => CompiledToDto(entity);

    public static LegacyImport ToEntity(this CreateLegacyImportDto dto) => new()
    {
        Source = dto.Source,
        Outcome = dto.Outcome,
        Summary = dto.Summary
    };
}
