using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.SchoolSchedules.Dtos;
using web.Repositories.SchoolSchedules.Interfaces;
using web.Repositories.SchoolSchedules.Mappers;

namespace web.Repositories.SchoolSchedules;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class SchoolScheduleRepository(IDbContextFactory<WebDbContext> dbContextFactory) : ISchoolScheduleRepository
{
    public async Task<IReadOnlyList<SchoolScheduleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await dbContext.SchoolSchedules.AsNoTracking()
            .OrderBy(x => x.Position)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        return [.. entities.Select(x => x.ToDto())];
    }

    public async Task<SchoolScheduleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.SchoolSchedules.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity?.ToDto();
    }

    public async Task SaveAllAsync(IReadOnlyList<SchoolScheduleDto> schedules, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await dbContext.SchoolSchedules.ToDictionaryAsync(x => x.Id, cancellationToken);
        for (var position = 0; position < schedules.Count; position++)
        {
            var schedule = schedules[position];
            if (existing.Remove(schedule.Id, out var entity))
            {
                schedule.ApplyTo(entity, position);
            }
            else
            {
                dbContext.SchoolSchedules.Add(schedule.ToEntity(position));
            }
        }

        dbContext.SchoolSchedules.RemoveRange(existing.Values);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.SchoolSchedules.AnyAsync(cancellationToken);
    }
}
