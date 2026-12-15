namespace web.Services.Print.Dtos.Errors;

/// <summary>The print server's errors are ProblemDetails. The detail is English, so it only goes to the log.</summary>
public sealed record ErrorResponseDto
{
    public string? Title { get; init; }

    public string? Detail { get; init; }

    public int? Status { get; init; }
}
