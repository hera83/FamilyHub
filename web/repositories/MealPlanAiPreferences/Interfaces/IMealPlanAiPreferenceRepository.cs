using web.Repositories.MealPlanAiPreferences.Dtos;

namespace web.Repositories.MealPlanAiPreferences.Interfaces;

public interface IMealPlanAiPreferenceRepository
{
    /// <summary>The settings, or null when none have been saved yet.</summary>
    Task<MealPlanAiPreferenceDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the settings (the one row is created the first time).</summary>
    Task SaveAsync(MealPlanAiPreferenceDto preference, CancellationToken cancellationToken = default);
}
