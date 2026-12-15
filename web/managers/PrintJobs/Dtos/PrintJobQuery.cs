namespace web.Managers.PrintJobs.Dtos;

/// <summary>Filters for the job list. The print server only shows jobs sent with Family Hub's own key.</summary>
public sealed record PrintJobQuery
{
    public int? PrinterId { get; init; }

    public PrintJobStatus? Status { get; init; }

    public int Page { get; init; } = 1;

    /// <summary>At most 500 (the print server's limit).</summary>
    public int PageSize { get; init; } = 50;
}
