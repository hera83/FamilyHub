namespace web.Services.RecipeBook.Dtos.Errors;

/// <summary>The recipe book's errors are ProblemDetails, with the field errors in <see cref="Errors"/> for 400.</summary>
public sealed record ErrorResponseDto
{
    public string? Title { get; init; }

    public string? Detail { get; init; }

    public int? Status { get; init; }

    public Dictionary<string, string[]>? Errors { get; init; }
}
