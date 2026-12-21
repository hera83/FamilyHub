using System.Globalization;
using System.Text.Json;
using web.Managers.MealPlanAi.Dtos;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>
/// Reads the arguments the model sends with a tool call (a JSON text). Small models vary the form, so it is read leniently: a JSON
/// text inside a string, a list without <c>days</c> around it, and a few other field names. Pure functions – unit-tested.
/// </summary>
public static class AiToolArguments
{
    private static readonly string[] DateNames = ["date", "dato", "day", "dag"];
    private static readonly string[] IdNames = ["id", "dish", "recipe", "ret", "key"];

    /// <summary>The search of <c>search_recipes</c>: the words (empty = any dinner) and the most minutes, if any.</summary>
    public static (string Query, int? MaxMinutes) ReadSearch(string? arguments)
    {
        if (Parse(arguments) is not { ValueKind: JsonValueKind.Object } root)
        {
            return (string.Empty, null);
        }

        var query = Property(root, "query", "search", "q", "text") is { ValueKind: JsonValueKind.String } text ? text.GetString()!.Trim() : string.Empty;
        int? maxMinutes = Property(root, "maxMinutes", "max_minutes", "minutes") switch
        {
            { ValueKind: JsonValueKind.Number } number when number.TryGetInt32(out var value) && value > 0 => value,
            { ValueKind: JsonValueKind.String } textValue when int.TryParse(textValue.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0 => value,
            _ => null,
        };
        return (query, maxMinutes);
    }

    /// <summary>
    /// The proposal of <c>submit_plan</c>: a dish per date. A line that cannot be read becomes a Danish error the agent can correct,
    /// and the rest is still read, so its own errors come back too.
    /// </summary>
    public static (AiPlanProposal Proposal, IReadOnlyList<string> Errors) ReadPlan(string? arguments)
    {
        var root = Parse(arguments);
        var days = root switch
        {
            { ValueKind: JsonValueKind.Array } list => list,
            { ValueKind: JsonValueKind.Object } value when Property(value, "days", "plan", "dage") is { } inner => Parse(inner),
            _ => null,
        };

        if (days is not { ValueKind: JsonValueKind.Array } items)
        {
            return (new AiPlanProposal([]), ["Forslaget kunne ikke læses. Send days som en liste med date (ÅÅÅÅ-MM-DD) og id (fx »mambeno:345« eller »bog:12«) for hver dag."]);
        }

        List<AiProposedDish> dishes = [];
        List<string> errors = [];
        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add("Hver dag i days skal have date og id.");
                continue;
            }

            var dateText = Property(item, DateNames) is { ValueKind: JsonValueKind.String } date ? date.GetString()!.Trim() : null;
            var idText = Property(item, IdNames) switch
            {
                { ValueKind: JsonValueKind.String } text => text.GetString()!.Trim(),
                { ValueKind: JsonValueKind.Number } number => number.GetRawText(),
                _ => null,
            };

            if (!DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            {
                errors.Add(dateText is null
                    ? "En dag i days mangler date. Skriv datoen som ÅÅÅÅ-MM-DD."
                    : $"»{dateText}« er ikke en dato. Skriv datoen som ÅÅÅÅ-MM-DD.");
                continue;
            }

            if (!AiDishKeys.TryParse(idText, out var key))
            {
                errors.Add(idText is null
                    ? $"{AiPlanValidation.Day(day)} mangler id."
                    : $"»{idText}« til {AiPlanValidation.Day(day, lower: true)} er ikke et id. Skriv id'et præcis som i søgningen, fx »mambeno:345« eller »bog:12«.");
                continue;
            }

            dishes.Add(new AiProposedDish(day, key));
        }

        return (new AiPlanProposal(dishes), errors);
    }

    /// <summary>
    /// A proposal the model wrote as text instead of calling <c>submit_plan</c>: the JSON from the first "{" or "[" to the last "}" or
    /// "]". Null when there is none, so the agent is asked to use the tools.
    /// </summary>
    public static string? PlanInText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var start = text.IndexOfAny(['{', '[']);
        var end = text.LastIndexOfAny(['}', ']']);
        if (start < 0 || end <= start)
        {
            return null;
        }

        var json = text[start..(end + 1)];
        return ReadPlan(json).Proposal.Dishes.Count > 0 ? json : null;
    }

    // A JSON value, also when it is a JSON text in a string (some models send the arguments twice encoded). Null when unreadable.
    private static JsonElement? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement.Clone();
            return root.ValueKind == JsonValueKind.String ? ParseOnce(root.GetString()) : root;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static JsonElement? Parse(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? ParseOnce(value.GetString()) : value;

    private static JsonElement? ParseOnce(string? json)
    {
        try
        {
            using var document = JsonDocument.Parse(json ?? string.Empty);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // The first property with one of the names, case ignored.
    private static JsonElement? Property(JsonElement value, params string[] names)
    {
        foreach (var property in value.EnumerateObject())
        {
            if (names.Any(name => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                return property.Value;
            }
        }

        return null;
    }
}
