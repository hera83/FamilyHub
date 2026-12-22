using Microsoft.Extensions.Options;
using web.Infrastructure.Time;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlanAi.Interfaces;
using web.Managers.MealPlanAi.Rules;
using web.Managers.Recipes.Dtos;
using web.Managers.Recipes.Rules;
using web.Repositories.Dinners.Interfaces;
using web.Repositories.MealPlanAiPreferences.Dtos;
using web.Repositories.MealPlanAiPreferences.Interfaces;
using web.Repositories.MealPlanPreferences.Interfaces;
using web.Services.Mambeno.Dtos;
using web.Services.Mambeno.Interface;
using web.Services.OpenAIService.Configuration;
using web.Services.OpenAIService.Interfaces;

namespace web.Managers.MealPlanAi;

/// <summary>
/// The AI suggestions for the meal plan: the family's settings (AI-autoforslag, the wishes and how many dinners are reused) and
/// whether the AI server and Mambeno are set up and answer, and the agent that proposes dinners for a week (MealPlanAiManager.Agent.cs).
/// Shared by every screen (singleton): <see cref="Changed"/> tells the others when the settings are saved or the agent moves on. The
/// only writer of the <c>MealPlanAiPreferences</c> row, which it keeps whole in memory. The meal plan and the number of people are only
/// read.
/// </summary>
/// <param name="ai">
/// Creates the AI service for one call. Its constructor throws when <c>OpenAI</c> is not set up, so it is only created once
/// <see cref="MealPlanAiSetup"/> says it is (Program.cs).
/// </param>
/// <param name="mambeno">Creates the Mambeno client for one call, once <see cref="MambenoSetup"/> says it is set up.</param>
public sealed partial class MealPlanAiManager(
    IMealPlanAiPreferenceRepository preferenceRepository,
    IDinnerRepository dinnerRepository,
    IMealPlanPreferenceRepository mealPlanPreferenceRepository,
    Func<IOpenAIService> ai,
    Func<IMambeno> mambeno,
    IOptions<OpenAIOptions> openAIOptions,
    IConfiguration configuration,
    IHubClock clock,
    ILogger<MealPlanAiManager> logger) : IMealPlanAiManager
{
    // One writer of the row at a time.
    private readonly SemaphoreSlim gate = new(1, 1);

    // One check at a time: a second screen waits and gets the same answer.
    private readonly SemaphoreSlim checkGate = new(1, 1);

    private volatile MealPlanAiPreferenceDto stored = MealPlanAiRules.DefaultPreference;
    private volatile MealPlanAiHealth health = MealPlanAiHealth.Unknown;

    public event Action? Changed;

    public MealPlanAiSettings Settings => stored.ToSettings();

    public MealPlanAiSetup Setup => MealPlanAiSetup.From(openAIOptions.Value, configuration);

    public bool IsConfigured => Setup.IsConfigured;

    public MealPlanAiHealth Health => health;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var preference = await preferenceRepository.GetAsync(cancellationToken) ?? MealPlanAiRules.DefaultPreference;
        var settings = preference.ToSettings();
        stored = preference with
        {
            Wish = settings.Wish,
            ReuseCount = settings.ReuseCount,
            UseMambeno = settings.UseMambeno,
            UseRecipeBook = settings.UseRecipeBook,
            UseOwnDishes = settings.UseOwnDishes,
        };
        NotifyChanged();
    }

    public async Task<MealPlanAiSettings> SaveSettingsAsync(MealPlanAiSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var clean = settings.Normalized();
        var switched = false;
        await gate.WaitAsync(cancellationToken);
        try
        {
            // The rest of the row (where Sunday's run has got to) is kept as it is. Switched on, the latest Sunday counts as run, so the
            // first run is the coming Sunday (AiSchedule.LatestSunday) – and then plans both next week and the week after.
            var next = stored with
            {
                AutoSuggest = clean.AutoSuggest,
                Wish = clean.Wish,
                ReuseCount = clean.ReuseCount,
                UseMambeno = clean.UseMambeno,
                UseRecipeBook = clean.UseRecipeBook,
                UseOwnDishes = clean.UseOwnDishes,
            };
            if (clean.AutoSuggest && !stored.AutoSuggest)
            {
                var latest = AiSchedule.LatestSunday(clock.Now, clock.TimeZone);
                next = next with { LastAutoRun = next.LastAutoRun > latest ? next.LastAutoRun : latest };
            }

            switched = clean.AutoSuggest != stored.AutoSuggest;
            await preferenceRepository.SaveAsync(next, cancellationToken);
            stored = next;
        }
        finally
        {
            gate.Release();
        }

        // Never the wish itself: only whether there is one.
        logger.LogInformation(
            "Meal plan AI settings saved: auto-suggest {AutoSuggest}, wish {HasWish}, reuse {ReuseCount}, Mambeno {UseMambeno}, recipe book {UseRecipeBook}, own dishes {UseOwnDishes}",
            clean.AutoSuggest, clean.Wish.Length > 0, clean.ReuseCount, clean.UseMambeno, clean.UseRecipeBook, clean.UseOwnDishes);
        if (switched)
        {
            // A new start for Sunday's run: no retry from before, and the worker works out when to look again.
            RetryAt = null;
            Wake();
        }

        NotifyChanged();
        return clean;
    }

    public async Task<MealPlanAiHealth> CheckAsync(bool force = false, CancellationToken cancellationToken = default)
    {
        var setup = Setup;
        if (!setup.IsConfigured)
        {
            return health;
        }

        if (!force && IsFresh(health))
        {
            return health;
        }

        await checkGate.WaitAsync(cancellationToken);
        try
        {
            // Another screen may have asked while this one waited.
            if (!force && IsFresh(health))
            {
                return health;
            }

            var aiCheck = CheckAiAsync(setup, cancellationToken);
            var mambenoCheck = CheckMambenoAsync(setup.Mambeno, cancellationToken);
            await Task.WhenAll(aiCheck, mambenoCheck);
            var (aiProblem, modelFound) = await aiCheck;

            var previous = health;
            var next = new MealPlanAiHealth
            {
                CheckedAt = clock.Now,
                AiProblem = aiProblem,
                ModelFound = modelFound,
                MambenoProblem = await mambenoCheck,
            };
            health = next;
            LogChange(previous, next);
            if (previous.AiProblem != next.AiProblem || previous.ModelFound != next.ModelFound || previous.MambenoProblem != next.MambenoProblem)
            {
                NotifyChanged();
            }

            return next;
        }
        finally
        {
            checkGate.Release();
        }
    }

    private bool IsFresh(MealPlanAiHealth current) =>
        current.CheckedAt is { } at && clock.Now - at < MealPlanAiRules.CheckInterval;

    /// <summary>The models on the AI server (fast, and it needs the key), and whether the meal plan's model is one of them.</summary>
    private async Task<(AiServerProblem? Problem, bool? ModelFound)> CheckAiAsync(MealPlanAiSetup setup, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(MealPlanAiRules.AiCheckTimeout);
        try
        {
            var models = await ai().GetModelsAsync(timeout.Token);
            return (null, models.Data.Any(m => string.Equals(m.Id, setup.Model, StringComparison.Ordinal)));
        }
        catch (Exception ex) when (AiServerErrors.Translate(ex, cancellationToken.IsCancellationRequested) is { } problem)
        {
            if (health.AiProblem != problem)
            {
                // The exception's message has the status code and the endpoint, never the server's error body.
                logger.LogWarning(ex, "The AI server did not answer the meal plan's check ({Problem})", problem);
            }

            return (problem, null);
        }
    }

    /// <summary>Mambeno's categories: a small call that needs the key (Health/Get is anonymous and would not notice a wrong key).</summary>
    private async Task<MambenoProblem?> CheckMambenoAsync(MambenoSetup setup, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(setup.RequestTimeout);
        try
        {
            await mambeno().GetAllCategoriesAsync(new GetAllCategoriesRequestDto(), timeout.Token);
            return null;
        }
        catch (Exception ex) when (MambenoErrors.Translate(ex, cancellationToken.IsCancellationRequested) is { } failure)
        {
            if (health.MambenoProblem != failure.Problem)
            {
                logger.LogWarning(failure, "Mambeno did not answer the meal plan's AI check ({Problem}, {StatusCode})",
                    failure.Problem, (int?)failure.UpstreamStatusCode);
            }

            return failure.Problem;
        }
    }

    private void LogChange(MealPlanAiHealth previous, MealPlanAiHealth next)
    {
        if (previous.ModelFound != false && next.ModelFound == false)
        {
            logger.LogWarning("The AI server does not have the meal plan's model (MealPlanAi:Model or OpenAI:Model)");
        }

        if (previous.CheckedAt is not null && !previous.IsOk && next.IsOk)
        {
            logger.LogInformation("The AI server and Mambeno answer the meal plan's AI check again");
        }
    }

    private void NotifyChanged()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A MealPlanAiManager.Changed handler failed");
        }
    }
}
