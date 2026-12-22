using web.Repositories.SchoolSchedules.Dtos;

namespace web.Managers.SchoolSchedules.Interfaces;

public interface ISchoolScheduleManager
{
    /// <summary>Raised after a successful save. May be raised from any thread – components use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>Every schedule in the order of the tabs.</summary>
    IReadOnlyList<SchoolScheduleDto> Schedules { get; }

    SchoolScheduleDto? Find(Guid id);

    /// <summary>Reads the schedules from the database. Called once at startup, after the old data is imported.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a schedule last. Throws <see cref="InvalidOperationException"/> when there is no room for more.</summary>
    Task<SchoolScheduleDto> AddAsync(SchoolScheduleDto schedule, CancellationToken cancellationToken = default);

    /// <summary>Changes one schedule. Returns the saved version – null when it no longer exists (removed on another screen).</summary>
    Task<SchoolScheduleDto?> UpdateAsync(Guid id, Func<SchoolScheduleDto, SchoolScheduleDto> update, CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes several schedules in one save – e.g. the same holiday for two children. Returns the saved versions, in the order
    /// of the tabs, without those that no longer exist. When the save fails, none of them change.
    /// </summary>
    Task<IReadOnlyList<SchoolScheduleDto>> UpdateManyAsync(IReadOnlyCollection<Guid> ids, Func<SchoolScheduleDto, SchoolScheduleDto> update, CancellationToken cancellationToken = default);

    /// <summary>Removes a schedule and returns it with its position, so "Fortryd" can put it back.</summary>
    Task<(SchoolScheduleDto Schedule, int Index)?> RemoveAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Puts a removed schedule back where it was ("Fortryd").</summary>
    Task RestoreAsync(SchoolScheduleDto schedule, int index, CancellationToken cancellationToken = default);
}
