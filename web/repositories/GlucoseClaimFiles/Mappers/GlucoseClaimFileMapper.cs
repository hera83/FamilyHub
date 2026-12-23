using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.GlucoseClaimFiles.Dtos;

namespace web.Repositories.GlucoseClaimFiles.Mappers;

public static class GlucoseClaimFileMapper
{
    public static readonly Expression<Func<GlucoseClaimFile, GlucoseClaimFileDto>> ToDtoExpression = x => new GlucoseClaimFileDto
    {
        Id = x.Id,
        ClaimId = x.ClaimId,
        Kind = x.Kind,
        OriginalFileName = x.OriginalFileName,
        ContentType = x.ContentType,
        SizeBytes = x.SizeBytes,
        CreatedAt = new DateTimeOffset(DateTime.SpecifyKind(x.CreatedAt, DateTimeKind.Utc)),
    };

    private static readonly Func<GlucoseClaimFile, GlucoseClaimFileDto> CompiledToDto = ToDtoExpression.Compile();

    public static GlucoseClaimFileDto ToDto(this GlucoseClaimFile entity) => CompiledToDto(entity);

    public static GlucoseClaimFile ToEntity(this CreateGlucoseClaimFileDto dto, string relativePath, long sizeBytes) => new()
    {
        ClaimId = dto.ClaimId,
        Kind = dto.Kind,
        OriginalFileName = dto.OriginalFileName.Trim(),
        RelativePath = relativePath,
        ContentType = dto.ContentType.Trim().ToLowerInvariant(),
        SizeBytes = sizeBytes,
    };
}
