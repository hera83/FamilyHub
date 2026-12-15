using web.Managers.PrintJobs.Dtos;
using web.Services.Print.Dtos.Health;
using web.Services.Print.Dtos.Print;

namespace web.Managers.PrintJobs.Rules;

/// <summary>Translation between the print server's Dtos and Family Hub's print jobs and printers. Pure functions, unit-tested.</summary>
public static class PrintMapping
{
    public static PrintServerStatus ToStatus(HealthResponseDto dto, DateTimeOffset now)
    {
        var printers = (dto.Printers ?? []).Select(ToPrinter).ToList();
        return new PrintServerStatus
        {
            IsHealthy = printers.Any(p => p.IsOnline),
            Printers = printers,
            CheckedAt = dto.TimestampUtc is null ? now : Utc(dto.TimestampUtc),
        };
    }

    public static PrinterInfo ToPrinter(PrinterHealthDto dto) => new()
    {
        Id = dto.Id,
        Name = Text(dto.Name) is { Length: > 0 } name ? name : $"Printer {dto.Id}",
        IsOnline = dto.IsOnline,
        State = Blank(dto.State),
        StateReasons = List(dto.StateReasons),
        IsAcceptingJobs = dto.IsAcceptingJobs,
        Error = Blank(dto.Error),
    };

    public static PrintJob ToJob(PrintJobResponseDto dto)
    {
        // An unknown status (a newer print server) is treated as "still going" unless the server says it is done.
        var status = Enum.TryParse<PrintJobStatus>(dto.Status, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : dto.IsFinished ? PrintJobStatus.Completed : PrintJobStatus.Queued;
        return new PrintJob
        {
            Id = dto.Id,
            PrinterId = dto.PrinterId,
            PrinterName = Text(dto.PrinterName),
            Status = status,
            IsFinished = dto.IsFinished || status.IsFinished(),
            StatusMessage = Blank(dto.StatusMessage),
            PageCount = Math.Max(0, dto.PageCount),
            PagesToPrint = Math.Max(0, dto.PagesToPrint),
            Pages = Blank(dto.Pages),
            Copies = Math.Max(1, dto.Copies),
            Color = dto.Color,
            Duplex = dto.Duplex,
            Attempts = Math.Max(0, dto.Attempts),
            NextAttemptAt = dto.NextAttemptAt is null ? null : Utc(dto.NextAttemptAt),
            PrinterJobState = Blank(dto.PrinterJobState),
            PrinterJobStateReasons = List(dto.PrinterJobStateReasons),
            ImpressionsCompleted = dto.PrinterImpressionsCompleted,
            CreatedAt = Utc(dto.CreatedAt),
            UpdatedAt = Utc(dto.UpdatedAt),
            FinishedAt = dto.FinishedAt is null ? null : Utc(dto.FinishedAt),
        };
    }

    public static PrintJobPage ToPage(PrintJobSearchResponseDto dto) => new()
    {
        Items = [.. (dto.Items ?? []).Select(ToJob)],
        TotalCount = Math.Max(0, dto.TotalCount),
        Page = Math.Max(1, dto.Page),
        PageSize = Math.Max(0, dto.PageSize),
    };

    public static SearchPrintJobsRequestDto ToRequest(PrintJobQuery query) => new()
    {
        PrinterId = query.PrinterId,
        Status = query.Status?.ToString(),
        Page = query.Page,
        PageSize = query.PageSize,
    };

    public static SubmitPrintJobRequestDto ToRequest(int printerId, ReadOnlySpan<byte> pdf, PrintOptions options) => new()
    {
        PrinterId = printerId,
        DocumentBase64 = Convert.ToBase64String(pdf),
        Copies = options.Copies,
        Color = options.Color,
        Duplex = options.Duplex,
        Pages = string.IsNullOrWhiteSpace(options.Pages) ? null : options.Pages.Trim(),
    };

    /// <summary>The print server sends UTC, with or without "Z" (EF Core reads it back without a kind).</summary>
    public static DateTimeOffset Utc(DateTime? value) => value switch
    {
        null => DateTimeOffset.MinValue,
        { Kind: DateTimeKind.Unspecified } v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)),
        { } v => new DateTimeOffset(v.ToUniversalTime()),
    };

    private static IReadOnlyList<string> List(List<string?>? values) =>
        [.. (values ?? []).Select(Text).Where(v => v.Length > 0)];

    private static string Text(string? value) => value?.Trim() ?? string.Empty;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
