using web.Services.Print.Dtos.Health;
using web.Services.Print.Dtos.Print;

namespace web.Services.Print.Interfaces;

/// <summary>
/// The Print API calls a standard key may use: <c>GET /Health</c> and <c>/Print/*</c>, one method per endpoint. The printer
/// administration (<c>/Hp</c>, <c>/Keys</c>, <c>/Log</c>) needs the master key and is left to the print server's Swagger UI.
/// Throws <see cref="PrintException"/>.
/// </summary>
public interface IPrintService
{
    /// <summary>The key and the address are set (<c>Print:ApiKey</c>, <c>Print:BaseUrl</c>).</summary>
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);

    /// <summary>The printer chosen in <c>Print:PrinterId</c>, or null for the only printer on the print server.</summary>
    Task<int?> GetConfiguredPrinterIdAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /Health</c>: every active printer and whether it answers right now (takes up to ~3 s). 503 (no printer online) is a normal answer.</summary>
    Task<HealthResponseDto> GetHealthAsync(CancellationToken cancellationToken = default);

    /// <summary><c>POST /Print/Submit</c>: queues the PDF on the print server. Answers at once; the job is printed in the background.</summary>
    Task<PrintJobResponseDto> SubmitAsync(SubmitPrintJobRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>GET /Print/GetStatus/{id}</c>. Null if the job does not exist (or was sent with another key).</summary>
    Task<PrintJobResponseDto?> GetJobAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary><c>GET /Print/GetAll</c>: one page of the jobs sent with this key, newest first.</summary>
    Task<PrintJobSearchResponseDto> SearchJobsAsync(SearchPrintJobsRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>POST /Print/Cancel/{id}</c>: removes a queued job, or asks the printer to stop one it is printing. 409 while it is being sent or when it is done.</summary>
    Task<PrintJobResponseDto> CancelAsync(Guid id, CancellationToken cancellationToken = default);
}
