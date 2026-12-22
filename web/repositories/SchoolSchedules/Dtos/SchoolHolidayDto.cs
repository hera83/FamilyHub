namespace web.Repositories.SchoolSchedules.Dtos;

/// <summary>
/// A holiday for one child: from the first to the last day off, both included. On those days the schedule has no lessons –
/// also none from the school's calendar – so neither the school page nor the home screen card says the child has school.
/// The rules (merging, clean-up, texts) are in <c>SchoolHolidays</c>.
/// </summary>
public sealed record SchoolHolidayDto
{
    /// <summary>The longest holiday – also a university's summer break.</summary>
    public const int MaxDays = 180;

    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>The first day off.</summary>
    public DateOnly From { get; init; }

    /// <summary>The last day off – the child is back at school the next school day.</summary>
    public DateOnly To { get; init; }

    public bool Includes(DateOnly date) => date >= From && date <= To;
}
