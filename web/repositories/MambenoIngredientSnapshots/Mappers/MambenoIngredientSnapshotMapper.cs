using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Storage;
using web.Repositories.MambenoIngredientSnapshots.Dtos;

namespace web.Repositories.MambenoIngredientSnapshots.Mappers;

/// <summary>The copy is one JSON value (camelCase), like the recipe book's copy.</summary>
public static class MambenoIngredientSnapshotMapper
{
    /// <summary>Throws <see cref="JsonException"/> if the content cannot be read.</summary>
    public static MambenoIngredientSnapshotDto ToDto(this MambenoIngredientSnapshot entity) =>
        JsonSerializer.Deserialize<MambenoIngredientSnapshotDto>(entity.Content, HubJson.Compact) ?? new MambenoIngredientSnapshotDto();

    public static MambenoIngredientSnapshot ToEntity(this MambenoIngredientSnapshotDto dto) => new() { Content = ToContent(dto) };

    public static void ApplyTo(this MambenoIngredientSnapshotDto dto, MambenoIngredientSnapshot entity) => entity.Content = ToContent(dto);

    private static string ToContent(MambenoIngredientSnapshotDto dto) => JsonSerializer.Serialize(dto, HubJson.Compact);
}
