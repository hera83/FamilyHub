using System.Text.Json.Serialization;

namespace web.Repositories.RecipeBookSnapshots.Dtos;

/// <summary>The recipe book's difficulty levels. In JSON and on the screen: "Let", "Middel", "Svær".</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RecipeDifficulty>))]
public enum RecipeDifficulty
{
    [JsonStringEnumMemberName("Let")]
    Easy,

    [JsonStringEnumMemberName("Middel")]
    Medium,

    [JsonStringEnumMemberName("Svær")]
    Hard,
}
