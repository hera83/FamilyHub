namespace web.Managers.PrintJobs.Dtos;

/// <summary>One page of the print server's job list, newest first.</summary>
public sealed record PrintJobPage
{
    public IReadOnlyList<PrintJob> Items { get; init; } = [];

    public int TotalCount { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; }

    public bool HasMore => Page * PageSize < TotalCount;
}
