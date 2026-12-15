namespace web.Services.Print.Dtos.Print;

/// <summary><c>POST /Print/Submit</c>: a PDF as base64 and how to print it.</summary>
public sealed record SubmitPrintJobRequestDto
{
    public int PrinterId { get; init; }

    public string DocumentBase64 { get; init; } = string.Empty;

    /// <summary>1–99.</summary>
    public int Copies { get; init; } = 1;

    public bool Color { get; init; }

    /// <summary>Both sides, flipped on the long edge.</summary>
    public bool Duplex { get; init; }

    /// <summary>"2-9", "5", "1,3,5-7" or "3-". Null = all.</summary>
    public string? Pages { get; init; }
}
