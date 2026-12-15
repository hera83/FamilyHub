namespace web.Services.RecipeBook;

/// <summary>The recipe book's rules for photos: formats and size.</summary>
public static class RecipeImages
{
    public const long MaxBytes = 10 * 1024 * 1024;

    public static IReadOnlyList<string> AllowedExtensions { get; } = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    /// <summary>The MIME type for an allowed file name, otherwise null.</summary>
    public static string? ContentType(string? fileName) => Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        _ => null,
    };
}
