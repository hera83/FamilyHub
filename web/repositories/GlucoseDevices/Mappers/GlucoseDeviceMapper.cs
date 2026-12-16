using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Repositories.GlucoseDevices.Mappers;

public static class GlucoseDeviceMapper
{
    public static readonly Expression<Func<GlucoseDevice, GlucoseDeviceDto>> ToDtoExpression = x => new GlucoseDeviceDto
    {
        MemberId = x.MemberId,
        Kind = x.Kind,
        IntervalDays = x.IntervalDays,
        ChangedAt = x.ChangedAt == null ? null : new DateTimeOffset(x.ChangedAt.Value, TimeSpan.Zero),
    };

    private static readonly Func<GlucoseDevice, GlucoseDeviceDto> CompiledToDto = ToDtoExpression.Compile();

    public static GlucoseDeviceDto ToDto(this GlucoseDevice entity) => CompiledToDto(entity);

    public static GlucoseDevice ToEntity(this GlucoseDeviceDto dto)
    {
        var entity = new GlucoseDevice { MemberId = dto.MemberId, Kind = dto.Kind };
        dto.ApplyTo(entity);
        return entity;
    }

    /// <summary>The interval and the change time. Member and kind are the row's key and never change.</summary>
    public static void ApplyTo(this GlucoseDeviceDto dto, GlucoseDevice entity)
    {
        entity.IntervalDays = dto.IntervalDays;
        entity.ChangedAt = dto.ChangedAt?.UtcDateTime;
    }
}
