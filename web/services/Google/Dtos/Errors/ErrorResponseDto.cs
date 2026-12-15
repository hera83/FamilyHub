namespace web.Services.Google.Dtos.Errors;

/// <summary>An error from the Calendar API: <c>{"error": {"code": 404, "message": "Not Found"}}</c>.</summary>
public sealed class ErrorResponseDto
{
    public ErrorDto? Error { get; init; }
}
