namespace web.Services.Print.Dtos.Health;

/// <summary>One printer in the health check.</summary>
public sealed record PrinterHealthDto
{
    public int Id { get; init; }

    public string? Name { get; init; }

    /// <summary>The printer answered within a few seconds.</summary>
    public bool IsOnline { get; init; }

    /// <summary>"idle", "processing" or "stopped". Null when offline.</summary>
    public string? State { get; init; }

    /// <summary>IPP keywords, e.g. "media-empty-error".</summary>
    public List<string?>? StateReasons { get; init; }

    public bool? IsAcceptingJobs { get; init; }

    /// <summary>Why it counts as offline (English).</summary>
    public string? Error { get; init; }
}
