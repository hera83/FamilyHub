using System.Globalization;
using web.Data.Models;
using web.Repositories.GroceryRules.Dtos;

namespace web.Repositories.GroceryRules.Mappers;

public static class GroceryRuleMapper
{
    // PackSizes is one text column ("400;500"), so the rows are mapped in memory and not projected in SQL.
    public static GroceryRuleDto ToDto(this GroceryRule entity) => new()
    {
        Key = entity.Key,
        Mode = entity.Mode,
        PackMeasure = entity.PackMeasure,
        PackSizes = ParsePackSizes(entity.PackSizes),
        Section = entity.Section,
    };

    public static GroceryRule ToEntity(this GroceryRuleDto dto)
    {
        var entity = new GroceryRule { Key = dto.Key };
        dto.ApplyTo(entity);
        return entity;
    }

    /// <summary>
    /// Every field but the key, which is the row's identity. <see cref="GroceryRule.IsStaple"/> is left as it is: the family's old
    /// choice stays in the table, but Mambeno's ingredient list decides the staples now.
    /// </summary>
    public static void ApplyTo(this GroceryRuleDto dto, GroceryRule entity)
    {
        entity.Mode = dto.Mode;
        entity.PackMeasure = dto.PackMeasure;
        entity.PackSizes = FormatPackSizes(dto.PackSizes);
        entity.Section = dto.Section;
    }

    /// <summary>"400;500" → [400, 500]. Invalid and non-positive sizes are left out.</summary>
    public static IReadOnlyList<double> ParsePackSizes(string? text) =>
    [
        .. (text ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var size) ? size : 0)
            .Where(s => s > 0 && double.IsFinite(s)),
    ];

    public static string FormatPackSizes(IEnumerable<double> sizes) =>
        string.Join(';', sizes.Select(s => s.ToString(CultureInfo.InvariantCulture)));
}
