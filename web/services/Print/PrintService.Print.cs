using System.Globalization;
using web.Services.Print.Dtos.Print;

namespace web.Services.Print;

// Print jobs (/Print/*).
public partial class PrintService
{
    internal const int SubmitTimeoutFactor = 3;

    public Task<PrintJobResponseDto> SubmitAsync(SubmitPrintJobRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendAsync<PrintJobResponseDto>(HttpMethod.Post, "Print/Submit", request, Call.Submit, cancellationToken, SubmitTimeoutFactor);
    }

    public async Task<PrintJobResponseDto?> GetJobAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await SendAsync<PrintJobResponseDto>(HttpMethod.Get, $"Print/GetStatus/{id}", null, Call.Job, cancellationToken);
        }
        catch (PrintException ex) when (ex.Problem == PrintProblem.NotFound)
        {
            return null;
        }
    }

    public Task<PrintJobSearchResponseDto> SearchJobsAsync(SearchPrintJobsRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendAsync<PrintJobSearchResponseDto>(HttpMethod.Get, "Print/GetAll" + ToQueryString(request), null, Call.Job, cancellationToken);
    }

    public Task<PrintJobResponseDto> CancelAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<PrintJobResponseDto>(HttpMethod.Post, $"Print/Cancel/{id}", null, Call.Cancel, cancellationToken);

    internal static string ToQueryString(SearchPrintJobsRequestDto request)
    {
        var parts = new List<string>();
        if (request.PrinterId is { } printerId)
        {
            parts.Add("PrinterId=" + printerId.ToString(CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            parts.Add("Status=" + Uri.EscapeDataString(request.Status.Trim()));
        }

        parts.Add("Page=" + Math.Max(1, request.Page).ToString(CultureInfo.InvariantCulture));
        parts.Add("PageSize=" + Math.Clamp(request.PageSize, 1, SearchPrintJobsRequestDto.MaxPageSize).ToString(CultureInfo.InvariantCulture));
        return "?" + string.Join('&', parts);
    }
}
