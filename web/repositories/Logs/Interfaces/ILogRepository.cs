using web.Repositories.Logs.Dtos;

namespace web.Repositories.Logs.Interfaces;

public interface ILogRepository
{
    /// <summary>Searches log.db (read-only) with filter and paging, newest first. An empty result if log.db does not exist yet.</summary>
    Task<LogSearchResultDto> SearchAsync(SearchLogsDto search, CancellationToken cancellationToken = default);
}
