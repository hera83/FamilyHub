using web.Data.Models;
using web.Infrastructure.LegacyData.Interfaces;
using web.Managers.MealPlans.Rules;
using web.Repositories.Dinners.Dtos;
using web.Repositories.Dinners.Interfaces;

namespace web.Infrastructure.LegacyData;

/// <summary>
/// The planned dinners from the table <c>Dinners</c> in <c>madplan/madplan.db</c>. Dates are kept as they are. In the oldest
/// schema a day had only one dish, which becomes the main course (as in the old app).
/// </summary>
public class DinnersImport(IDinnerRepository dinnerRepository) : ILegacyDataImport
{
    public string Source => $"{LegacyMealPlanDatabase.FileName} (Dinners)";

    public async Task<LegacyImportResult?> ImportAsync(LegacyDataFolder folder, CancellationToken cancellationToken)
    {
        var path = folder.GetPath(LegacyMealPlanDatabase.FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        if (await dinnerRepository.AnyAsync(cancellationToken))
        {
            return LegacyImportResult.Skipped("Madplanen havde allerede retter");
        }

        await using var database = await LegacyMealPlanDatabase.OpenAsync(path, cancellationToken);
        var rows = await database.ReadAsync("Dinners", cancellationToken);
        var dishes = new List<DinnerDto>();
        foreach (var row in rows)
        {
            if (LegacyMealPlanDatabase.Date(row, "Date") is not { } date)
            {
                continue;
            }

            var course = row.ContainsKey("Course") ? LegacyMealPlanDatabase.EnumValue<DinnerCourse>(row, "Course") : DinnerCourse.Main;
            if (course is null || dishes.Any(d => d.Date == date && d.Course == course))
            {
                continue;
            }

            var recipeId = LegacyMealPlanDatabase.Integer(row, "RecipeId") is { } id and > 0 and <= int.MaxValue ? (int?)id : null;
            var title = MealPlanRules.Limit((LegacyMealPlanDatabase.Text(row, "Title") ?? string.Empty).Trim(), Dinner.MaxTitleLength);
            dishes.Add(new DinnerDto(date, course.Value, recipeId, title));
        }

        await dinnerRepository.AddRangeAsync(dishes, cancellationToken);
        return LegacyImportResult.Imported(Summary("Retter", dishes.Count, rows.Count));
    }

    internal static string Summary(string what, int imported, int rows) =>
        imported == rows ? $"{what}: {imported}" : $"{what}: {imported}, sprunget over: {rows - imported}";
}
