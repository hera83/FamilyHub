using System.Linq.Expressions;
using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Storage;
using web.Repositories.Dinners.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Repositories.Dinners.Mappers;

/// <summary>The recipe from Mambeno is JSON in the same format as the recipe book's copy (camelCase, enums as text).</summary>
public static class DinnerMapper
{
    // ReadRecipe and ReadItems run in the app, after the row is read (EF Core evaluates the last projection there).
    public static readonly Expression<Func<Dinner, DinnerDto>> ToDtoExpression =
        x => new DinnerDto(x.Date, x.Course, x.RecipeId, x.Title, ReadRecipe(x.MambenoRecipe), x.Servings, ReadItems(x.Items));

    private static readonly Func<Dinner, DinnerDto> CompiledToDto = ToDtoExpression.Compile();

    public static DinnerDto ToDto(this Dinner entity) => CompiledToDto(entity);

    public static Dinner ToEntity(this DinnerDto dto) => new()
    {
        Date = dto.Date,
        Course = dto.Course,
        RecipeId = dto.RecipeId,
        Title = dto.Title,
        MambenoRecipe = WriteRecipe(dto.MambenoRecipe),
        Servings = dto.Servings,
        Items = WriteItems(dto.Items),
    };

    /// <summary>The dish on the row's date and course. Date and course are the row's key and stay.</summary>
    public static void ApplyTo(this DinnerDto dto, Dinner entity)
    {
        entity.RecipeId = dto.RecipeId;
        entity.Title = dto.Title;
        entity.MambenoRecipe = WriteRecipe(dto.MambenoRecipe);
        entity.Servings = dto.Servings;
        entity.Items = WriteItems(dto.Items);
    }

    /// <summary>
    /// The recipe from Mambeno, or null. A value that cannot be read gives null rather than an error, so one damaged dish never hides
    /// the week: the dish is then shown by its title, like the family's own text.
    /// </summary>
    public static RecipeDto? ReadRecipe(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<RecipeDto>(json, HubJson.Compact);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? WriteRecipe(RecipeDto? recipe) => recipe is null ? null : JsonSerializer.Serialize(recipe, HubJson.Compact);

    /// <summary>
    /// An extra's groceries, or null. A value that cannot be read gives null rather than an error (like <see cref="ReadRecipe"/>): the
    /// extra is then shown by its title and puts nothing on the shopping list.
    /// </summary>
    public static IReadOnlyList<string>? ReadItems(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<List<string?>>(json, HubJson.Compact) is { } items
                ? [.. items.Where(item => !string.IsNullOrWhiteSpace(item)).Select(item => item!)]
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? WriteItems(IReadOnlyList<string>? items) => items is null ? null : JsonSerializer.Serialize(items, HubJson.Compact);
}
