using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.GoogleAccounts.Dtos;

namespace web.Repositories.GoogleAccounts.Mappers;

public static class GoogleAccountMapper
{
    public static readonly Expression<Func<GoogleAccount, GoogleAccountDto>> ToDtoExpression = x => new GoogleAccountDto
    {
        Id = x.Id,
        GoogleUserId = x.GoogleUserId,
        Email = x.Email,
        ProtectedRefreshToken = x.ProtectedRefreshToken,
        ConnectedAt = x.ConnectedAt,
        NeedsReconnect = x.NeedsReconnect
    };

    private static readonly Func<GoogleAccount, GoogleAccountDto> CompiledToDto = ToDtoExpression.Compile();

    public static GoogleAccountDto ToDto(this GoogleAccount entity) => CompiledToDto(entity);

    public static GoogleAccount ToEntity(this GoogleAccountDto dto)
    {
        var entity = new GoogleAccount { GoogleUserId = dto.GoogleUserId };
        if (dto.Id != Guid.Empty)
        {
            entity.Id = dto.Id;
        }

        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this GoogleAccountDto dto, GoogleAccount entity)
    {
        entity.Email = dto.Email;
        entity.ProtectedRefreshToken = dto.ProtectedRefreshToken;
        entity.ConnectedAt = dto.ConnectedAt;
        entity.NeedsReconnect = dto.NeedsReconnect;
    }
}
