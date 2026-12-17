namespace web.Managers.PrintJobs.Dtos;

/// <summary>How to print a document. Everything is optional; the defaults suit a shopping list.</summary>
public sealed record PrintOptions
{
    public const int MaxCopies = 99;
    public const int MaxPagesLength = 200;

    public static PrintOptions Default { get; } = new();

    /// <summary>The printer. Null = <c>Print:PrinterId</c>, or the only printer on the print server.</summary>
    public Guid? PrinterId { get; init; }

    /// <summary>1–99.</summary>
    public int Copies { get; init; } = 1;

    /// <summary>False = black and white (saves the colour ink).</summary>
    public bool Color { get; init; }

    /// <summary>Both sides of the paper, flipped on the long edge like a book.</summary>
    public bool Duplex { get; init; }

    /// <summary>Which pages, e.g. "2-9", "5", "1,3,5-7" or "3-" (page 3 to the end). Null = all.</summary>
    public string? Pages { get; init; }
}
