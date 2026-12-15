namespace web.Services.Print.Dtos.Health;

/// <summary><c>GET /Health</c>: every active printer and whether it answers right now. Sent with 503 too, when no printer is online.</summary>
public sealed record HealthResponseDto
{
    /// <summary>"Healthy" or "Unhealthy".</summary>
    public string? Status { get; init; }

    public DateTime? TimestampUtc { get; init; }

    public int PrintersOnline { get; init; }

    public int PrintersTotal { get; init; }

    public List<PrinterHealthDto>? Printers { get; init; }
}
