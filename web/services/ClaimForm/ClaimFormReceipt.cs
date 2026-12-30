using System.Text.Json;

namespace web.Services.ClaimForm;

/// <summary>Reads the answer the form's server gives after »Send«. Pure functions, unit-tested.</summary>
public static class ClaimFormReceipt
{
    // The names an id or a case number may have, the most telling first.
    private static readonly string[] ReferenceNames =
        ["reference", "referencenumber", "casenumber", "caseid", "ticketnumber", "ticketid", "submissionid", "submissionuuid", "uuid", "id"];

    /// <summary>The id or number in the answer (at the top or one level down), or null when it has none or is not JSON.</summary>
    public static string? ReferenceOf(string? body)
    {
        using var document = Parse(body);
        if (document?.RootElement is not { ValueKind: JsonValueKind.Object } root)
        {
            return null;
        }

        List<JsonProperty> properties = [.. root.EnumerateObject()];
        properties.AddRange(root.EnumerateObject().Where(x => x.Value.ValueKind == JsonValueKind.Object).SelectMany(x => x.Value.EnumerateObject()));
        return ReferenceNames
            .SelectMany(name => properties.Where(x => Normalize(x.Name) == name))
            .Select(x => x.Value.ValueKind switch
            {
                JsonValueKind.String => x.Value.GetString()?.Trim(),
                JsonValueKind.Number => x.Value.GetRawText(),
                _ => null,
            })
            .FirstOrDefault(x => !string.IsNullOrEmpty(x));
    }

    /// <summary>The address the form goes to after »Send« instead of showing its own text, or null.</summary>
    public static string? RedirectOf(string? body)
    {
        using var document = Parse(body);
        return document?.RootElement is { ValueKind: JsonValueKind.Object } root
            && root.TryGetProperty("redirect", out var redirect) && redirect.ValueKind == JsonValueKind.Object
            && redirect.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String
            ? url.GetString()
            : null;
    }

    /// <summary>The form's text after »Send« without its empty lines (it has many between the paragraphs), or null when there is none.</summary>
    public static string? TextOf(string? text)
    {
        var lines = (text ?? string.Empty).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return lines.Length == 0 ? null : string.Join('\n', lines);
    }

    private static string Normalize(string name) => name.Replace("_", "").Replace("-", "").ToLowerInvariant();

    private static JsonDocument? Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
