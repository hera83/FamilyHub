using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Repositories.GlucoseDevices.Mappers;

public static class GlucoseDeviceChangeMapper
{
    public static readonly Expression<Func<GlucoseDeviceChange, DeviceProductDto>> ToProductExpression = x => new DeviceProductDto
    {
        Reference = x.Reference,
        Lot = x.Lot,
        ManufacturedOn = x.ManufacturedOn,
        ExpiresOn = x.ExpiresOn,
    };

    private static readonly Func<GlucoseDeviceChange, DeviceProductDto> CompiledToProduct = ToProductExpression.Compile();

    public static DeviceProductDto ToProductDto(this GlucoseDeviceChange entity) => CompiledToProduct(entity);

    public static readonly Expression<Func<GlucoseDeviceChange, DeviceChangeDto>> ToChangeExpression = x => new DeviceChangeDto
    {
        Id = x.Id,
        ChangedAt = new DateTimeOffset(x.ChangedAt, TimeSpan.Zero),
        Product = new DeviceProductDto
        {
            Reference = x.Reference,
            Lot = x.Lot,
            ManufacturedOn = x.ManufacturedOn,
            ExpiresOn = x.ExpiresOn,
        },
    };

    /// <summary>A change has something on it when any of the box's fields is filled in.</summary>
    public static readonly Expression<Func<GlucoseDeviceChange, bool>> HasProductExpression =
        x => x.Reference != null || x.Lot != null || x.ManufacturedOn != null || x.ExpiresOn != null;

    /// <summary>The box's fields; null clears them all.</summary>
    public static void ApplyTo(this DeviceProductDto? product, GlucoseDeviceChange entity)
    {
        entity.Reference = string.IsNullOrWhiteSpace(product?.Reference) ? null : product.Reference;
        entity.Lot = product?.Lot;
        entity.ManufacturedOn = product?.ManufacturedOn;
        entity.ExpiresOn = product?.ExpiresOn;
    }
}
