namespace web.Managers.Recipes.Rules;

/// <summary>
/// Mambeno's pictures of its recipes: which addresses are real pictures, and what a downloaded picture is.
/// Mambeno's <c>imageUrl</c> is a public, absolute address on mambeno.dk, or – when Mambeno has no picture – the address
/// of its default image ("Billede ikke fundet"), which the app never shows or copies.
/// </summary>
public static class MambenoImages
{
    /// <summary>The path <c>imageUrl</c> has when Mambeno has no picture of the recipe.</summary>
    public const string DefaultImagePath = "/api/Images/GetDefault";

    /// <summary>The address of a real picture, or <c>null</c> for none, Mambeno's default image or an address that is not http(s).</summary>
    public static string? Picture(string? imageUrl)
    {
        var text = imageUrl?.Trim();
        if (string.IsNullOrEmpty(text) || !Uri.TryCreate(text, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
        {
            return null;
        }

        return url.AbsolutePath.TrimEnd('/').EndsWith(DefaultImagePath, StringComparison.OrdinalIgnoreCase) ? null : text;
    }

    /// <summary>
    /// The file extension for a picture's first bytes – jpg, png, webp or gif, the formats the recipe book takes – or <c>null</c>.
    /// Read from the bytes, because the address need not end in one.
    /// </summary>
    public static string? Extension(ReadOnlySpan<byte> bytes) => bytes switch
    {
        [0xFF, 0xD8, 0xFF, ..] => ".jpg",
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => ".png",
        [0x47, 0x49, 0x46, 0x38, 0x37 or 0x39, 0x61, ..] => ".gif",
        [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => ".webp",
        _ => null,
    };

    /// <summary>The file name a Mambeno picture is put on the recipe book's copy with, or <c>null</c> when it is not a picture the book takes.</summary>
    public static string? FileName(int mambenoId, ReadOnlySpan<byte> bytes) =>
        Extension(bytes) is { } extension ? $"mambeno-{mambenoId}{extension}" : null;
}
