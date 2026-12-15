namespace web.Services.Print.Dtos.Print;

/// <summary>One page of <c>GET /Print/GetAll</c>, newest first.</summary>
public sealed record PrintJobSearchResponseDto
{
    public List<PrintJobResponseDto>? Items { get; init; }

    public int TotalCount { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }
}
