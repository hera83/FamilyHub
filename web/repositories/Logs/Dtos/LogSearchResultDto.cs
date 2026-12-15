namespace web.Repositories.Logs.Dtos;

/// <summary>One page of a log search, newest first.</summary>
public class LogSearchResultDto
{
    public List<LogDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
