using web.Data.Models;
using web.Infrastructure.LegacyData.Interfaces;
using web.Managers.ShoppingLists.Rules;
using web.Repositories.GroceryRules.Dtos;
using web.Repositories.GroceryRules.Interfaces;
using web.Repositories.GroceryRules.Mappers;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The family's own way of buying groceries from the table <c>GroceryRules</c> in <c>madplan/madplan.db</c>. Values the app no longer
/// knows fall back to the defaults (the total, no packs, the section "Andet").
/// </summary>
public class GroceryRulesImport(IGroceryRuleRepository groceryRuleRepository) : ILegacyDataImport
{
    public string Source => $"{LegacyMealPlanDatabase.FileName} (GroceryRules)";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(LegacyMealPlanDatabase.FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await groceryRuleRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Indkøbslisten havde allerede egne regler");
        }

        await using var database = await LegacyMealPlanDatabase.OpenAsync(path, cancellationToken);
        var rows = await database.ReadAsync("GroceryRules", cancellationToken);
        var rules = new List<GroceryRuleDto>();
        foreach (var row in rows)
        {
            var key = LegacyMealPlanDatabase.Text(row, "Key");
            if (string.IsNullOrWhiteSpace(key) || key.Length > GroceryRule.MaxKeyLength || rules.Any(r => r.Key == key))
            {
                continue;
            }

            rules.Add(new GroceryRuleDto
            {
                Key = key,
                IsStaple = LegacyMealPlanDatabase.Integer(row, "IsStaple") is { } staple && staple != 0,
                Mode = LegacyMealPlanDatabase.EnumValue<BuyMode>(row, "Mode") ?? BuyMode.Total,
                PackMeasure = LegacyMealPlanDatabase.EnumValue<Measure>(row, "PackMeasure"),
                PackSizes = GroceryRuleMapper.ParsePackSizes(LegacyMealPlanDatabase.Text(row, "PackSizes")),
                Section = LegacyMealPlanDatabase.EnumValue<GrocerySection>(row, "Section") ?? GrocerySection.Other,
            }.Normalized());
        }

        await groceryRuleRepository.AddRangeAsync(rules, cancellationToken);
        return LegacyImportResult.Imported(DinnersImport.Summary("Egne regler", rules.Count, rows.Count));
    }
}
