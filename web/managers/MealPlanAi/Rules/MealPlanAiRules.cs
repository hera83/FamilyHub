using web.Data.Models;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.Recipes.Dtos;
using web.Managers.Recipes.Rules;
using web.Repositories.MealPlanAiPreferences.Dtos;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>The AI settings' limits, defaults and texts as pure functions – unit-tested.</summary>
public static class MealPlanAiRules
{
    /// <summary>The fewest reused dinners in a week: 0 = only new dishes.</summary>
    public const int MinReuse = 0;

    /// <summary>The most reused dinners in a week: all seven.</summary>
    public const int MaxReuse = 7;

    /// <summary>Until the family chooses.</summary>
    public const int DefaultReuse = 2;

    /// <summary>The weeks a reused dish can come from (the week before this one and the one before that are skipped).</summary>
    public const int ReuseWeeks = 12;

    public const int MaxWishLength = MealPlanAiPreference.MaxWishLength;

    /// <summary>The most calls to the model for one job – search, proposals and wish reviews together – so a small model never runs in circles.</summary>
    public const int MaxCalls = 20;

    /// <summary>The longest a job may take. The first call after a pause takes about 30 seconds while the server loads the model.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromMinutes(10);

    /// <summary>The agent's temperature: some variety, so the weeks are not all alike.</summary>
    public const double AgentTemperature = 0.7;

    /// <summary>The most lines a search gives the agent, and the most of them from the recipe book.</summary>
    public const int SearchLines = 12;

    /// <inheritdoc cref="SearchLines"/>
    public const int BookSearchLines = 4;

    /// <summary>Recipes asked from Mambeno per search (one page), and the last page a search starts on at random.</summary>
    public const int MambenoPageSize = 20;

    /// <inheritdoc cref="MambenoPageSize"/>
    public const int MaxRandomPage = 25;

    /// <summary>
    /// The conversation's size in characters before old search results are shortened (<c>AiPrompts.Compact</c>): about 6,000 tokens, so
    /// it fits the AI server's context (Ollama: OLLAMA_CONTEXT_LENGTH) with room for the answer.
    /// </summary>
    public const int MaxConversationCharacters = 20_000;

    /// <summary>The servers are asked at most this often when the settings page opens.</summary>
    public static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

    /// <summary>How long the AI server may take to list its models (it answers in well under a second).</summary>
    public static readonly TimeSpan AiCheckTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Switched off, no wishes, 2 reused dinners and nothing planned yet: what a new household starts with.</summary>
    public static MealPlanAiPreferenceDto DefaultPreference { get; } = new() { ReuseCount = DefaultReuse };

    /// <summary>"Kun nye retter", "2 af 7 aftener".</summary>
    public static string ReuseText(int count) => count <= 0 ? "Kun nye retter" : $"{count} af 7 aftener";

    /// <summary>The wish without spaces around it, with \n line ends and at most <see cref="MaxWishLength"/> characters.</summary>
    public static string CleanWish(string? wish)
    {
        var text = (wish ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();
        return text.Length <= MaxWishLength ? text : text[..MaxWishLength].TrimEnd();
    }

    /// <summary>
    /// The text for the InfoBox on Madplan-indstillinger, or null when both servers answered (or have not been asked yet).
    /// <paramref name="model"/> is the model the meal plan uses (<see cref="MealPlanAiSetup.Model"/>).
    /// </summary>
    public static string? HealthText(MealPlanAiHealth health, string model)
    {
        ArgumentNullException.ThrowIfNull(health);
        List<string> problems = [];
        if (health.AiProblem is { } ai)
        {
            problems.Add(AiServerErrors.Message(ai));
        }
        else if (health.ModelFound == false)
        {
            problems.Add($"AI-serveren har ikke modellen »{model}«.");
        }

        if (health.MambenoProblem is { } mambeno)
        {
            problems.Add(mambeno == MambenoProblem.Offline
                ? MambenoErrors.OfflineMessage
                : "Mambeno kan ikke bruges lige nu.");
        }

        return problems.Count == 0 ? null : string.Join(" ", problems);
    }

    /// <summary>What the agent is doing, for the screens. Null when it is idle.</summary>
    public static string? PhaseText(AiPlanPhase phase) => phase switch
    {
        AiPlanPhase.Preparing => "Gør klar",
        AiPlanPhase.Searching => "Søger efter retter",
        AiPlanPhase.Checking => "Tjekker forslaget",
        AiPlanPhase.Reviewing => "Vurderer ønskerne",
        _ => null,
    };

    /// <summary>Why the agent came back without a proposal, in the family's words.</summary>
    public static string ProblemText(AiPlanProblem problem) => problem switch
    {
        AiPlanProblem.NotConfigured => "AI-forslag er ikke sat op.",
        AiPlanProblem.AiOffline => "AI-serveren kan ikke nås lige nu.",
        AiPlanProblem.MambenoOffline => MambenoErrors.OfflineMessage,
        AiPlanProblem.NoValidPlan => "AI fandt ikke et forslag, der overholder reglerne. Prøv igen.",
        _ => "AI-forslaget mislykkedes. Prøv igen senere.",
    };

    extension(MealPlanAiHealth health)
    {
        /// <summary>Both servers answered and the model is there.</summary>
        public bool IsOk => health.CheckedAt is not null && health.AiProblem is null && health.ModelFound != false && health.MambenoProblem is null;
    }

    extension(MealPlanAiSettings settings)
    {
        /// <summary>Within the limits and with a clean wish: also for values saved by an older version.</summary>
        public MealPlanAiSettings Normalized() => settings with
        {
            Wish = CleanWish(settings.Wish),
            ReuseCount = Math.Clamp(settings.ReuseCount, MinReuse, MaxReuse),
        };
    }

    extension(MealPlanAiPreferenceDto preference)
    {
        /// <summary>The settings the family sees, within the limits.</summary>
        public MealPlanAiSettings ToSettings() => new MealPlanAiSettings
        {
            AutoSuggest = preference.AutoSuggest,
            Wish = preference.Wish,
            ReuseCount = preference.ReuseCount,
        }.Normalized();
    }
}
