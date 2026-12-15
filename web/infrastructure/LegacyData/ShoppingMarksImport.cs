using web.Data.Models;
using web.Infrastructure.LegacyData.Interfaces;
using web.Repositories.ShoppingMarks.Dtos;
using web.Repositories.ShoppingMarks.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>The week's crossed-out groceries and missing staples from the table <c>ShoppingMarks</c> in <c>madplan/madplan.db</c>.</summary>
public class ShoppingMarksImport(IShoppingMarkRepository shoppingMarkRepository) : ILegacyDataImport
{
    public string Source => $"{LegacyMealPlanDatabase.FileName} (ShoppingMarks)";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(LegacyMealPlanDatabase.FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await shoppingMarkRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Indkøbslisten havde allerede afkrydsninger");
        }

        await using var database = await LegacyMealPlanDatabase.OpenAsync(path, cancellationToken);
        var rows = await database.ReadAsync("ShoppingMarks", cancellationToken);
        var marks = new List<ShoppingMarkDto>();
        foreach (var row in rows)
        {
            var week = LegacyMealPlanDatabase.Date(row, "Week");
            var key = LegacyMealPlanDatabase.Text(row, "Key");
            var flags = (ShoppingMarkFlags)((LegacyMealPlanDatabase.Integer(row, "Marks") ?? 0) & (long)(ShoppingMarkFlags.Done | ShoppingMarkFlags.Needed));
            if (week is null || string.IsNullOrWhiteSpace(key) || key.Length > GroceryRule.MaxKeyLength || flags == ShoppingMarkFlags.None
                || marks.Any(m => m.Week == week && m.Key == key))
            {
                continue;
            }

            marks.Add(new ShoppingMarkDto(week.Value, key, flags));
        }

        await shoppingMarkRepository.AddRangeAsync(marks, cancellationToken);
        return LegacyImportResult.Imported(DinnersImport.Summary("Afkrydsninger", marks.Count, rows.Count));
    }
}
