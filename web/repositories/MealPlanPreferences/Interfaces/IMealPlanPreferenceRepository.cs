using web.Repositories.MealPlanPreferences.Dtos;

namespace web.Repositories.MealPlanPreferences.Interfaces;

public interface IMealPlanPreferenceRepository
{
    /// <summary>The settings, or null when none have been saved yet.</summary>
    Task<MealPlanPreferenceDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the settings (the one row is created the first time).</summary>
    Task SaveAsync(MealPlanPreferenceDto preference, CancellationToken cancellationToken = default);
}
