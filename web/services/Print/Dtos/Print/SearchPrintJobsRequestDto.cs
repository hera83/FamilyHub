namespace web.Services.Print.Dtos.Print;

/// <summary>The filters for <c>GET /Print/GetAll</c>. The print server only shows jobs sent with Family Hub's own key.</summary>
public sealed record SearchPrintJobsRequestDto
{
    public const int MaxPageSize = 500;

    public int? PrinterId { get; init; }

    /// <summary>"Queued", "Printing" … Null = all.</summary>
    public string? Status { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 50;
}
