using System.Text.Json;
using web.Managers.PrintJobs.Dtos;
using web.Services.Print.Dtos;

namespace web.Managers.PrintJobs.Rules;

/// <summary>Translation between the print client's Dtos and Family Hub's print jobs and printers. Pure functions, unit-tested.</summary>
public static class PrintMapping
{
    private static readonly JsonSerializerOptions JobJson = new(JsonSerializerDefaults.Web);

    /// <summary>Printers without an id are left out: nothing can be sent to them.</summary>
    public static PrintServerStatus ToStatus(GetHealthResponseDto dto, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var printers = (dto.Printers ?? []).Select(TryToPrinter).OfType<PrinterInfo>().ToList();
        return new PrintServerStatus
        {
            IsHealthy = printers.Any(p => p.IsOnline),
            Printers = printers,
            CheckedAt = dto.TimestampUtc is { } checkedAt ? Utc(checkedAt) : now,
        };
    }

    public static PrinterInfo? TryToPrinter(PrinterHealthDto? dto) => dto is { Id: { } id } && id != Guid.Empty
        ? new PrinterInfo
        {
            Id = id,
            Name = Text(dto.Name) is { Length: > 0 } name ? name : "Printer",
            IsOnline = dto.IsOnline ?? false,
            State = Blank(dto.State),
            StateReasons = List(dto.StateReasons),
            IsAcceptingJobs = dto.IsAcceptingJobs,
            Error = Blank(dto.Error),
        }
        : null;

    // The print server answers Submit, GetById and Cancel with the same job as in the job list, but the client has a Dto for each.
    public static PrintJob ToJob(SubmitPrintJobsResponseDto dto) => ToJob(AsItem(dto));

    public static PrintJob ToJob(GetByIdPrintJobsResponseDto dto) => ToJob(AsItem(dto));

    public static PrintJob ToJob(CancelPrintJobsResponseDto dto) => ToJob(AsItem(dto));

    /// <summary>A job without an id cannot be followed: that answer is unexpected (<see cref="JsonException"/>, like an answer that cannot be read).</summary>
    public static PrintJob ToJob(PrintJobItemDto dto) =>
        TryToJob(dto) ?? throw new JsonException("Printserveren svarede med et printjob uden id.");

    /// <summary>Null for a job without an id.</summary>
    public static PrintJob? TryToJob(PrintJobItemDto? dto)
    {
        if (dto is not { Id: { } id } || id == Guid.Empty)
        {
            return null;
        }

        var isFinished = dto.IsFinished ?? false;

        // An unknown status (a newer print server) is treated as "still going" unless the server says it is done.
        var status = Enum.TryParse<PrintJobStatus>(dto.Status, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : isFinished ? PrintJobStatus.Completed : PrintJobStatus.Queued;
        return new PrintJob
        {
            Id = id,
            PrinterId = dto.PrinterId ?? Guid.Empty,
            PrinterName = Text(dto.PrinterName),
            Status = status,
            IsFinished = isFinished || status.IsFinished(),
            StatusMessage = Blank(dto.StatusMessage),
            PageCount = Math.Max(0, dto.PageCount ?? 0),
            PagesToPrint = Math.Max(0, dto.PagesToPrint ?? 0),
            Pages = Blank(dto.Pages),
            Copies = Math.Max(1, dto.Copies ?? 1),
            Color = dto.Color ?? false,
            Duplex = dto.Duplex ?? false,
            Attempts = Math.Max(0, dto.Attempts ?? 0),
            NextAttemptAt = dto.NextAttemptAt is { } next ? Utc(next) : null,
            PrinterJobState = Blank(dto.PrinterJobState),
            PrinterJobStateReasons = List(dto.PrinterJobStateReasons),
            ImpressionsCompleted = dto.PrinterImpressionsCompleted,
            CreatedAt = dto.CreatedAt is { } created ? Utc(created) : DateTimeOffset.MinValue,
            UpdatedAt = dto.UpdatedAt is { } updated ? Utc(updated) : DateTimeOffset.MinValue,
            FinishedAt = dto.FinishedAt is { } finished ? Utc(finished) : null,
        };
    }

    /// <summary>Jobs without an id are left out.</summary>
    public static PrintJobPage ToPage(GetAllPrintJobsResponseDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new PrintJobPage
        {
            Items = [.. (dto.Items ?? []).Select(TryToJob).OfType<PrintJob>()],
            TotalCount = Math.Max(0, dto.TotalCount ?? 0),
            Page = Math.Max(1, dto.Page ?? 1),
            PageSize = Math.Max(0, dto.PageSize ?? 0),
        };
    }

    /// <summary>The page and the page size are kept within the print server's limits: the client refuses anything else before sending.</summary>
    public static GetAllPrintJobsRequestDto ToRequest(PrintJobQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return new GetAllPrintJobsRequestDto
        {
            PrinterId = query.PrinterId,
            Status = query.Status?.ToString(),
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, PrintJobQuery.MaxPageSize),
        };
    }

    public static SubmitPrintJobsRequestDto ToRequest(Guid printerId, ReadOnlySpan<byte> pdf, PrintOptions options) => new()
    {
        PrinterId = printerId,
        DocumentBase64 = Convert.ToBase64String(pdf),
        Copies = options.Copies,
        Color = options.Color,
        Duplex = options.Duplex,
        Pages = string.IsNullOrWhiteSpace(options.Pages) ? null : options.Pages.Trim(),
    };

    /// <summary>
    /// The print server's times are UTC (its documentation). It sends them with or without "Z" (EF Core reads them back without a
    /// kind), and System.Text.Json reads a time without an offset as the machine's local time. So the clock time is kept and read as UTC.
    /// </summary>
    public static DateTimeOffset Utc(DateTimeOffset value) =>
        value.Offset == TimeSpan.Zero ? value : new DateTimeOffset(value.DateTime, TimeSpan.Zero);

    // The four job Dtos have the same JSON (PrintMappingTests checks it), so one translation serves them all.
    private static PrintJobItemDto AsItem<T>(T dto) where T : class
    {
        ArgumentNullException.ThrowIfNull(dto);
        return JsonSerializer.SerializeToElement(dto, JobJson).Deserialize<PrintJobItemDto>(JobJson)!;
    }

    private static IReadOnlyList<string> List(List<string>? values) =>
        [.. (values ?? []).Select(Text).Where(v => v.Length > 0)];

    private static string Text(string? value) => value?.Trim() ?? string.Empty;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
