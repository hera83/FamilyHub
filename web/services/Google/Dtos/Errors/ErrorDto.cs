namespace web.Services.Google.Dtos.Errors;

public sealed class ErrorDto
{
    public int Code { get; init; }

    public string? Message { get; init; }
}
