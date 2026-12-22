using web.Managers.SchoolSchedules.Interfaces;
using web.Managers.SchoolSchedules.Rules;
using web.Repositories.SchoolSchedules.Dtos;
using web.Repositories.SchoolSchedules.Interfaces;

namespace web.Managers.SchoolSchedules;

/// <summary>
/// The children's timetables, shared by every screen (a singleton, the project's deviation 4). Every change is a function of
/// the newest version and saved under one lock, so two screens editing different lessons never overwrite each other.
/// A save that fails changes nothing on the screens. Screens subscribe to <see cref="Changed"/>.
/// </summary>
public sealed class SchoolScheduleManager(ISchoolScheduleRepository scheduleRepository, ILogger<SchoolScheduleManager> logger) : ISchoolScheduleManager
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private volatile IReadOnlyList<SchoolScheduleDto> schedules = [];

    public event Action? Changed;

    public IReadOnlyList<SchoolScheduleDto> Schedules => schedules;

    public SchoolScheduleDto? Find(Guid id) => schedules.FirstOrDefault(s => s.Id == id);

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            schedules = ScheduleEdits.Normalized(await scheduleRepository.GetAllAsync(cancellationToken));
        }
        finally
        {
            gate.Release();
        }

        Notify();
    }

    public async Task<SchoolScheduleDto> AddAsync(SchoolScheduleDto schedule, CancellationToken cancellationToken = default)
    {
        var added = schedule.Normalized();
        await SaveAsync(current =>
        {
            if (current.Count >= ScheduleEdits.MaxSchedules)
            {
                throw new InvalidOperationException("Der er ikke plads til flere skemaer.");
            }

            return [.. current, added];
        }, cancellationToken);
        return added;
    }

    public async Task<SchoolScheduleDto?> UpdateAsync(Guid id, Func<SchoolScheduleDto, SchoolScheduleDto> update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);

        SchoolScheduleDto? saved = null;
        await SaveAsync(current =>
        {
            if (current.FirstOrDefault(s => s.Id == id) is not { } schedule)
            {
                return current;
            }

            saved = update(schedule).Normalized() with { Id = id };
            return [.. current.Select(s => s.Id == id ? saved : s)];
        }, cancellationToken);
        return saved;
    }

    public async Task<IReadOnlyList<SchoolScheduleDto>> UpdateManyAsync(IReadOnlyCollection<Guid> ids, Func<SchoolScheduleDto, SchoolScheduleDto> update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(update);

        List<SchoolScheduleDto> saved = [];
        await SaveAsync(current =>
        {
            saved = [];
            return [.. current.Select(schedule =>
            {
                if (!ids.Contains(schedule.Id))
                {
                    return schedule;
                }

                var updated = update(schedule).Normalized() with { Id = schedule.Id };
                saved.Add(updated);
                return updated;
            })];
        }, cancellationToken);
        return saved;
    }

    public async Task<(SchoolScheduleDto Schedule, int Index)?> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        (SchoolScheduleDto, int)? removed = null;
        await SaveAsync(current =>
        {
            var index = current.ToList().FindIndex(s => s.Id == id);
            if (index < 0)
            {
                return current;
            }

            removed = (current[index], index);
            return [.. current.Where(s => s.Id != id)];
        }, cancellationToken);
        return removed;
    }

    public Task RestoreAsync(SchoolScheduleDto schedule, int index, CancellationToken cancellationToken = default) =>
        SaveAsync(current =>
        {
            if (current.Any(s => s.Id == schedule.Id))
            {
                return current;
            }

            var list = current.ToList();
            list.Insert(Math.Clamp(index, 0, list.Count), schedule);
            return list;
        }, cancellationToken);

    private async Task SaveAsync(Func<IReadOnlyList<SchoolScheduleDto>, IReadOnlyList<SchoolScheduleDto>> change, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var updated = ScheduleEdits.Normalized(change(schedules));
            await scheduleRepository.SaveAllAsync(updated, cancellationToken);
            schedules = updated;
        }
        finally
        {
            gate.Release();
        }

        Notify();
    }

    private void Notify()
    {
        if (Changed is not { } handlers)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList().Cast<Action>())
        {
            try
            {
                handler();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "School schedule subscriber failed");
            }
        }
    }
}
