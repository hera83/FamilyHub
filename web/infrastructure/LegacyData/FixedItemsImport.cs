using web.Infrastructure.LegacyData.Interfaces;
using web.Managers.ShoppingLists.Dtos;
using web.Managers.ShoppingLists.Rules;
using web.Repositories.FixedItems.Dtos;
using web.Repositories.FixedItems.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The fixed items on the shopping list from the table <c>FixedItems</c> in <c>madplan/madplan.db</c>. They get new ids; the old
/// numbers were only used inside the old app.
/// </summary>
public class FixedItemsImport(IFixedItemRepository fixedItemRepository) : ILegacyDataImport
{
    public string Source => $"{LegacyMealPlanDatabase.FileName} (FixedItems)";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(LegacyMealPlanDatabase.FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await fixedItemRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Indkøbslisten havde allerede faste varer");
        }

        await using var database = await LegacyMealPlanDatabase.OpenAsync(path, cancellationToken);
        var rows = await database.ReadAsync("FixedItems", cancellationToken);
        var items = new List<CreateFixedItemDto>();
        foreach (var row in rows)
        {
            if (FixedItemRules.CleanName(LegacyMealPlanDatabase.Text(row, "Name")) is not { } name)
            {
                continue;
            }

            // A week that cannot be read would turn a one-week item into an every-week item, so it is left out.
            var weekText = LegacyMealPlanDatabase.Text(row, "Week");
            var week = LegacyMealPlanDatabase.Date(row, "Week");
            if (!string.IsNullOrEmpty(weekText) && week is null)
            {
                continue;
            }

            // Cleaned as when the family types it: an amount within the stepper, a known unit and the Monday of its week.
            var clean = new FixedItemDraft(name, LegacyMealPlanDatabase.Decimal(row, "Quantity") ?? 0, LegacyMealPlanDatabase.Text(row, "Unit") ?? string.Empty, week)
                .Normalized();
            items.Add(new CreateFixedItemDto { Name = clean.Name, Quantity = clean.Quantity, Unit = clean.Unit, Week = clean.Week });
        }

        await fixedItemRepository.AddRangeAsync(items, cancellationToken);
        return LegacyImportResult.Imported(DinnersImport.Summary("Faste varer", items.Count, rows.Count));
    }
}
