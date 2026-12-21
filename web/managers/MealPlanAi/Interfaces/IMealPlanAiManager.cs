using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlanAi.Rules;
using web.Repositories.RecipeBookSnapshots.Dtos;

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

    /// <summary>What the agent is doing (the running job, or how the last one ended). In memory only. <see cref="Changed"/> when it changes.</summary>
    AiPlanStatus Status { get; }

    /// <summary>
    /// Lets the agent find a main course for every empty day of <paramref name="job"/>'s week (from today, today only before 19:00):
    /// dishes to reuse from the last 12 weeks (<c>AiReuse</c>) and new ones from <paramref name="book"/> (the recipe book, as
    /// <c>IRecipeManager.Recipes</c> gives it) and Mambeno's dinners. Every proposal keeps the rules (<c>AiPlanValidation</c>), and
    /// the wishes are judged by the model. Reads the meal plan and the number of people, saves nothing. One job at a time: a second
    /// waits. Never throws for a server that fails: the result has the <see cref="AiPlanResult.Problem"/>.
    /// </summary>
    Task<AiPlanResult> ProposeAsync(AiPlanJob job, IReadOnlyList<RecipeDto> book, CancellationToken cancellationToken = default);
}
