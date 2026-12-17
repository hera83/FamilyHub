namespace web.Managers.PrintJobs.Dtos;

/// <summary>Filters for the job list. The print server only shows jobs sent with Family Hub's own key.</summary>
public sealed record PrintJobQuery
{
    /// <summary>The print server's limit for one page.</summary>
    public const int MaxPageSize = 500;

    public Guid? PrinterId { get; init; }

    public PrintJobStatus? Status { get; init; }

    public int Page { get; init; } = 1;

    /// <summary>1–500. Larger values are cut to 500.</summary>
    public int PageSize { get; init; } = 50;
}
