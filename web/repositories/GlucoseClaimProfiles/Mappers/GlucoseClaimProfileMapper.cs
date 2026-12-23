using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.GlucoseClaimProfiles.Dtos;

namespace web.Repositories.GlucoseClaimProfiles.Mappers;

public static class GlucoseClaimProfileMapper
{
    public static readonly Expression<Func<GlucoseClaimProfile, GlucoseClaimProfileDto>> ToDtoExpression = x => new GlucoseClaimProfileDto
    {
        MemberId = x.MemberId,
        PumpUserName = x.PumpUserName,
        Guardian = x.Guardian,
        Email = x.Email,
        Phone = x.Phone,
        Address = x.Address,
        PostalCode = x.PostalCode,
        City = x.City,
        PumpSerialNumber = x.PumpSerialNumber,
        Clinic = x.Clinic,
    };

    private static readonly Func<GlucoseClaimProfile, GlucoseClaimProfileDto> CompiledToDto = ToDtoExpression.Compile();

    public static GlucoseClaimProfileDto ToDto(this GlucoseClaimProfile entity) => CompiledToDto(entity);

    public static GlucoseClaimProfile ToEntity(this GlucoseClaimProfileDto dto)
    {
        var entity = new GlucoseClaimProfile { MemberId = dto.MemberId };
        dto.ApplyTo(entity);
        return entity;
    }

    /// <summary>Every detail. The member is the row's key and never changes.</summary>
    public static void ApplyTo(this GlucoseClaimProfileDto dto, GlucoseClaimProfile entity)
    {
        entity.PumpUserName = dto.PumpUserName;
        entity.Guardian = dto.Guardian;
        entity.Email = dto.Email;
        entity.Phone = dto.Phone;
        entity.Address = dto.Address;
        entity.PostalCode = dto.PostalCode;
        entity.City = dto.City;
        entity.PumpSerialNumber = dto.PumpSerialNumber;
        entity.Clinic = dto.Clinic;
    }
}
