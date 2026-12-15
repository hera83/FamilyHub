using System.Globalization;
using web.Services.Dexcom.Dtos.Logs;

namespace web.Services.Dexcom;

// The API's own log (/api/Logs/Search), with the master key.
public partial class DexcomService
{
    public Task<SearchLogsResponseDto> SearchLogsAsync(SearchLogsRequestDto request, CancellationToken cancellationToken = default)
    {
        EnsurePeriod(request.FromUtc, request.ToUtc);
        var query = ToQueryString(
            ("Level", request.Level),
            ("Text", request.Text),
            ("FromUtc", request.FromUtc is { } from ? ToQueryTime(from) : null),
            ("ToUtc", request.ToUtc is { } to ? ToQueryTime(to) : null),
            ("Page", request.Page?.ToString(CultureInfo.InvariantCulture)),
            ("PageSize", request.PageSize?.ToString(CultureInfo.InvariantCulture)));
        return SendAsync<SearchLogsResponseDto>(HttpMethod.Get, "api/Logs/Search" + query, null, DexcomKey.Master, cancellationToken);
    }
}
