using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlanAi.Rules;

namespace web.Managers.MealPlanAi.Interfaces;

public interface IMealPlanAiManager
{
    /// <summary>The settings were saved, or the servers' state changed. Raised on the thread that made the change.</summary>
    event Action? Changed;

    /// <summary>The family's AI settings (read at start-up by <see cref="LoadAsync"/>).</summary>
    MealPlanAiSettings Settings { get; }

    /// <summary>The AI server and Mambeno are both set up (read from the configuration on every call).</summary>
    bool IsConfigured { get; }

    /// <summary>The setup: whether each server is set up, and the model the meal plan uses.</summary>
    MealPlanAiSetup Setup { get; }

    /// <summary>Whether the servers answered the last time they were asked. In memory only.</summary>
    MealPlanAiHealth Health { get; }

    /// <summary>Reads the settings from app.db (at start-up).</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the settings within the limits (<c>MealPlanAiRules</c>) and returns what was saved.</summary>
    Task<MealPlanAiSettings> SaveSettingsAsync(MealPlanAiSettings settings, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the AI server for its models and Mambeno for its categories (both need the keys), at most every
    /// <c>MealPlanAiRules.CheckInterval</c> unless <paramref name="force"/>. Not set up = nothing is asked. Never throws for a server
    /// that does not answer: the answer is in <see cref="Health"/>.
    /// </summary>
    Task<MealPlanAiHealth> CheckAsync(bool force = false, CancellationToken cancellationToken = default);
}
