using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Storage;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Repositories.RecipeBookSnapshots.Mappers;

/// <summary>The copy is one JSON value (camelCase, enums as text), the same format as the old <c>madplan/opskrifter.json</c>.</summary>
public static class RecipeBookSnapshotMapper
{
    /// <summary>Throws <see cref="JsonException"/> if the content cannot be read.</summary>
    public static RecipeBookSnapshotDto ToDto(this RecipeBookSnapshot entity) =>
        JsonSerializer.Deserialize<RecipeBookSnapshotDto>(entity.Content, HubJson.Compact) ?? RecipeBookSnapshotDto.Empty;

    public static RecipeBookSnapshot ToEntity(this RecipeBookSnapshotDto dto) => new() { Content = ToContent(dto) };

    public static void ApplyTo(this RecipeBookSnapshotDto dto, RecipeBookSnapshot entity) => entity.Content = ToContent(dto);

    private static string ToContent(RecipeBookSnapshotDto dto) => JsonSerializer.Serialize(dto, HubJson.Compact);
}
