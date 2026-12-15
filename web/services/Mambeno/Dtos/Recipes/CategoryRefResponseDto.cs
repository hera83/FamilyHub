namespace web.Services.Mambeno.Dtos.Recipes;

/// <summary>A category as it appears on a recipe.</summary>
public sealed record CategoryRefResponseDto
{
    public int? Id { get; init; }

    public string? Name { get; init; }

    public string? Icon { get; init; }
}
