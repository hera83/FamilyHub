namespace web.Managers.Recipes.Rules;

/// <summary>
/// Mambeno's pictures of its recipes: which addresses are real pictures.
/// Mambeno's <c>imageUrl</c> is a public, absolute address on mambeno.dk, or – when Mambeno has no picture – the address
/// of its default image ("Billede ikke fundet"), which the app never shows.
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
}
