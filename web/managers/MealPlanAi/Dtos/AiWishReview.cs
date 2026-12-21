using System.Text.Json.Serialization;

namespace web.Managers.MealPlanAi.Dtos;

/// <summary>The model's judgement of a valid proposal against the family's wishes – the JSON it answers with (Danish field names).</summary>
public sealed record AiWishReview
{
    [JsonPropertyName("opfyldt")]
    public bool Met { get; init; }

    /// <summary>Short Danish sentences: what the proposal lacks. Never logged.</summary>
    [JsonPropertyName("problemer")]
    public IReadOnlyList<string> Problems { get; init; } = [];
}
