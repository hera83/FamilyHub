using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.MealPlanAiPreferences.Dtos;
using web.Repositories.MealPlanAiPreferences.Interfaces;
using web.Repositories.MealPlanAiPreferences.Mappers;

namespace web.Repositories.MealPlanAiPreferences;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class MealPlanAiPreferenceRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IMealPlanAiPreferenceRepository
{
    public async Task<MealPlanAiPreferenceDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.MealPlanAiPreferences.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(MealPlanAiPreferenceMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(MealPlanAiPreferenceDto preference, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preference);
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.MealPlanAiPreferences.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            dbContext.MealPlanAiPreferences.Add(preference.ToEntity());
        }
        else
        {
            preference.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
