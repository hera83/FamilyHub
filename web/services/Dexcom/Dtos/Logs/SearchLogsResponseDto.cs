namespace web.Services.Dexcom.Dtos.Logs;

/// <summary><c>GET /api/Logs/Search</c>: one page of the API's log, newest first.</summary>
public sealed record SearchLogsResponseDto
{
    public List<LogItemDto> Items { get; init; } = [];

    /// <summary>Lines that match the search in all.</summary>
    public int TotalCount { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }
}
