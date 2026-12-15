using web.Repositories.SchoolSchedules.Dtos;

namespace web.Repositories.SchoolSchedules.Interfaces;

public interface ISchoolScheduleRepository
{
    /// <summary>Every schedule in the order the tabs show them.</summary>
    Task<IReadOnlyList<SchoolScheduleDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>One schedule, or null if it does not exist.</summary>
    Task<SchoolScheduleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the schedules in the order given, with their ids, in one save: new ones are added, existing ones replaced,
    /// and schedules that are not in the list are deleted.
    /// </summary>
    Task SaveAllAsync(IReadOnlyList<SchoolScheduleDto> schedules, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
