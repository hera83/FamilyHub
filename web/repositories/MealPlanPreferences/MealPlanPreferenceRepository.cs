using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.MealPlanPreferences.Dtos;
using web.Repositories.MealPlanPreferences.Interfaces;
using web.Repositories.MealPlanPreferences.Mappers;

namespace web.Repositories.MealPlanPreferences;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class MealPlanPreferenceRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IMealPlanPreferenceRepository
{
    public async Task<MealPlanPreferenceDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.MealPlanPreferences.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(MealPlanPreferenceMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(MealPlanPreferenceDto preference, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preference);
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.MealPlanPreferences.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            dbContext.MealPlanPreferences.Add(preference.ToEntity());
        }
        else
        {
            preference.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
