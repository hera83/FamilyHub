using System.Diagnostics.CodeAnalysis;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlanAi.Rules;
using web.Repositories.Dinners.Dtos;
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

    /// <summary>
    /// Saves the settings within the limits (<c>MealPlanAiRules</c>, at least one of Mambeno and the recipe book on) and returns
    /// what was saved.
    /// </summary>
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
    /// dishes to reuse from the last 12 weeks (<c>AiReuse</c>, also the family's own dishes) and new ones from <paramref name="book"/>
    /// (the recipe book, as <c>IRecipeManager.Recipes</c> gives it) and Mambeno's dinners – only from the sources switched on in
    /// the job's settings. Every proposal keeps the rules (<c>AiPlanValidation</c>), and
    /// the wishes are judged by the model. Reads the meal plan and the number of people, saves nothing. One job at a time: a second
    /// waits. Never throws for a server that fails: the result has the <see cref="AiPlanResult.Problem"/>.
    /// </summary>
    Task<AiPlanResult> ProposeAsync(AiPlanJob job, IReadOnlyList<RecipeDto> book, CancellationToken cancellationToken = default);

    /// <summary>How the last job ended, with the dishes saved (for "Fortryd"). Null = none since start-up. In memory only.</summary>
    AiPlanOutcome? LastOutcome { get; }

    /// <summary>
    /// When Sunday's run is next (06:00 in the household's time, <c>AiSchedule.NextRun</c>), or now when one is due. Null when
    /// AI-autoforslag is off or not set up.
    /// </summary>
    DateTimeOffset? NextSundayRun { get; }

    /// <summary>When <c>MealPlanAiWorker</c> should look again without being woken: <see cref="NextSundayRun"/>, or a retry after a failure.</summary>
    DateTimeOffset? NextWake { get; }

    /// <summary>The week (any day of it) is waiting for AI or being filled now.</summary>
    bool IsPlanning(DateOnly week);

    /// <summary>
    /// Asks AI to fill the empty days of the week (any day of it). False when the week is already waiting or being filled. Wakes the
    /// worker and sends <see cref="Changed"/>. <paramref name="ingredients"/> is what the family has and wants used (the AI button's
    /// dialog, cleaned by <c>MealPlanAiRules.CleanIngredients</c>), only for <see cref="AiPlanTrigger.Button"/>: kept in the queue in
    /// memory with the week, never saved or logged.
    /// </summary>
    bool Request(DateOnly week, AiPlanTrigger trigger, string? ingredients = null);

    /// <summary>Completes when a job is asked for or AI-autoforslag is switched (the worker's wait).</summary>
    Task WaitForRequestAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Sunday's run: when AI-autoforslag is on, set up, a run is due (<c>AiSchedule.Due</c>) and no retry is waiting, the next week it
    /// plans (<c>AiSchedule.Weeks</c>) is asked for – one at a time. With no weeks left the run is marked done (<c>LastAutoRun</c>).
    /// True when a week was asked for.
    /// </summary>
    Task<bool> QueueSundayRunAsync(CancellationToken cancellationToken = default);

    /// <summary>The worker takes the next job, with the settings as they are now. A Sunday job is dropped if AI-autoforslag is off.</summary>
    bool TryTakeJob([NotNullWhen(true)] out AiPlanJob? job);

    /// <summary>
    /// The worker reports a job done with the dishes it saved. Sunday's run remembers the week as planned (<c>AutoPlannedThrough</c>),
    /// or, when a server did not answer (<c>MealPlanAiRules.ShouldRetry</c>), tries it again after <c>MealPlanAiRules.RetryInterval</c>.
    /// Sets <see cref="LastOutcome"/> and sends <see cref="Changed"/>.
    /// </summary>
    Task<AiPlanOutcome> CompleteAsync(AiPlanJob job, AiPlanResult result, IReadOnlyList<DinnerDto> saved, CancellationToken cancellationToken = default);
}
