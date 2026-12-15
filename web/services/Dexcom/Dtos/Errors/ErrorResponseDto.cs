namespace web.Services.Dexcom.Dtos.Errors;

/// <summary>The API's errors are ProblemDetails. The detail is only for the log.</summary>
public sealed record ErrorResponseDto
{
    public string? Title { get; init; }

    public string? Detail { get; init; }

    public int? Status { get; init; }
}
