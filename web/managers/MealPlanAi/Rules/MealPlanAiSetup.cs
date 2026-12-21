using web.Managers.Recipes.Rules;
using web.Services.OpenAIService.Configuration;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>
/// Whether the AI suggestions can be used: the AI server (<c>OpenAI</c>, valid after <see cref="OpenAIOptions.IsValid"/>) and Mambeno
/// (<see cref="MambenoSetup"/>) are both set up. Says nothing about whether they answer right now (<c>MealPlanAiManager.CheckAsync</c>).
/// </summary>
public sealed record MealPlanAiSetup
{
    public const string Section = "MealPlanAi";

    /// <summary>Both servers are set up, so Madplan-indstillinger shows the AI settings.</summary>
    public bool IsConfigured => AiConfigured && Mambeno.IsConfigured;

    /// <summary>The AI server's address and model are there and valid. Only then may the service be created (its constructor throws).</summary>
    public bool AiConfigured { get; init; }

    /// <summary>The model the meal plan asks: <c>MealPlanAi:Model</c>, or <c>OpenAI:Model</c> when it is empty.</summary>
    public string Model { get; init; } = string.Empty;

    public MambenoSetup Mambeno { get; init; } = new();

    public static MealPlanAiSetup From(OpenAIOptions openAI, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(openAI);
        ArgumentNullException.ThrowIfNull(configuration);
        var model = configuration[$"{Section}:Model"];
        return new MealPlanAiSetup
        {
            AiConfigured = !string.IsNullOrWhiteSpace(openAI.Url) && OpenAIOptions.IsValid(openAI),
            Model = string.IsNullOrWhiteSpace(model) ? openAI.Model.Trim() : model.Trim(),
            Mambeno = MambenoSetup.From(configuration),
        };
    }
}
