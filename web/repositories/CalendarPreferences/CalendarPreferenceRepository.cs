using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.CalendarPreferences.Dtos;
using web.Repositories.CalendarPreferences.Interfaces;
using web.Repositories.CalendarPreferences.Mappers;

namespace web.Repositories.CalendarPreferences;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class CalendarPreferenceRepository(IDbContextFactory<WebDbContext> dbContextFactory) : ICalendarPreferenceRepository
{
    public async Task<List<CalendarPreferenceDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.CalendarPreferences.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(CalendarPreferenceMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(IEnumerable<CalendarPreferenceDto> preferences, CancellationToken cancellationToken = default)
    {
        // The last one wins if a calendar is in the list twice.
        var byCalendar = preferences.GroupBy(x => x.CalendarId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last(), StringComparer.Ordinal);
        if (byCalendar.Count == 0)
        {
            return;
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var ids = byCalendar.Keys.ToList();
        var existing = await dbContext.CalendarPreferences
            .Where(x => ids.Contains(x.CalendarId))
            .ToDictionaryAsync(x => x.CalendarId, StringComparer.Ordinal, cancellationToken);

        foreach (var preference in byCalendar.Values)
        {
            if (existing.TryGetValue(preference.CalendarId, out var entity))
            {
                preference.ApplyTo(entity);
            }
            else
            {
                dbContext.CalendarPreferences.Add(preference.ToEntity());
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.CalendarPreferences.AnyAsync(cancellationToken);
    }
}
