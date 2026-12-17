namespace web.Managers.PrintJobs.Dtos;

/// <summary>The print server's health check: every active printer, online or not.</summary>
public sealed record PrintServerStatus
{
    /// <summary>At least one printer is online.</summary>
    public bool IsHealthy { get; init; }

    public IReadOnlyList<PrinterInfo> Printers { get; init; } = [];

    public DateTimeOffset CheckedAt { get; init; }

    public PrinterInfo? Find(Guid id) => Printers.FirstOrDefault(p => p.Id == id);
}
