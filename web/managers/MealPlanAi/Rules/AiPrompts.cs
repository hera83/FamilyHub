using System.Globalization;
using System.Text;
using System.Text.Json;
using web.Extensions;
using web.Managers.MealPlanAi.Dtos;
using web.Services.OpenAIService.Dtos;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>
/// What the agent is told, in Danish: the rules, the job, the two tools and the answers it gets back, and the wish review. The texts
/// are never logged (they hold the family's wishes and dishes). Pure functions – unit-tested.
/// </summary>
public static class AiPrompts
{
    public const string SearchTool = "search_recipes";
    public const string SubmitTool = "submit_plan";

    /// <summary>The first words of a search result, so an old one can be shortened when the conversation gets long (<see cref="Compact"/>).</summary>
    public const string SearchHeader = "Søgeresultat";

    public const string Accepted = "OK. Forslaget overholder reglerne og ønskerne.";

    public const string UseTools = "Brug værktøjerne: søg efter retter med search_recipes, og aflever hele ugen med submit_plan.";

    public const string CompactedSearch = SearchHeader + " fjernet for at spare plads. Id'erne i det kan stadig bruges. Søg igen, hvis du skal se retterne.";

    public const string System = """
        Du planlægger aftensmad for en dansk familie. Du har to værktøjer:
        - search_recipes søger efter aftensmad (hovedretter) i familiens opskriftsbog og hos Mambeno og giver én linje pr. ret med id, titel, tid og de vigtigste ingredienser.
        - submit_plan afleverer dit forslag til ugen: én ret pr. dag. Koden tjekker forslaget og svarer OK eller med fejl, som du skal rette.

        Regler:
        - Præcis én hovedret til hver af dagene i opgaven, ingen andre dage.
        - Kun aftensmad: aldrig desserter, kager, brød, slik, morgenmad eller tilbehør.
        - Brug kun id'er fra søgningen eller fra listen over retter til genbrug, skrevet præcis som der (fx "mambeno:345", "bog:12" eller "egen:1"). Gæt aldrig et id.
        - Ingen ret må stå to gange.
        - Tag det antal retter fra listen over retter til genbrug, som opgaven siger. Tag helst dem øverst, familien har fået dem sjældnest.
        - Har familien råvarer, de gerne vil have brugt, så søg på hver råvare med et kort ord (fx "kylling" for kyllingeinderlår eller "spidskål"), og vælg retter, hvor råvarerne er blandt ingredienserne.
        - Følg familiens ønsker, og sørg for variation i ugen: kød, kylling, fisk, vegetar og pasta, og ikke den samme slags ret to dage i træk.
        - Søg med ét eller to korte ord ad gangen (fx "pasta", "fisk", "kylling", "suppe", "vegetar"), og søg flere gange med forskellige ord.
        - Svar kun med værktøjskald, ikke med tekst.
        """;

    public const string ReviewSystem = """
        Du vurderer, om en uges aftensmad opfylder en dansk families ønsker og bruger de råvarer, familien gerne vil have brugt. Et ønske er opfyldt, hvis retterne rimeligt lever op til det.
        En råvare er brugt, hvis mindst én ret har den eller samme slags blandt ingredienserne (fx kylling eller kyllingebryst for kyllingeinderlår).
        Ønsker, der ikke handler om aftensmaden i denne uge, tæller som opfyldt. Svar kun med JSON.
        """;

    /// <summary>The two tools, in the form of OpenAI's function calling.</summary>
    public static IReadOnlyList<ToolDefinition> Tools { get; } =
    [
        Tool(SearchTool,
            $"Søger efter hovedretter til aftensmad i familiens opskriftsbog og hos Mambeno (kun aftensmad, aldrig desserter, kager eller tilbehør). Giver højst {MealPlanAiRules.SearchLines} linjer: id · titel · kategorier · tid · ingredienser. Retter, der ikke må bruges, er udeladt.",
            """
            {
              "type": "object",
              "properties": {
                "query": { "type": "string", "description": "Ét eller to ord, fx \"pasta\", \"fisk\" eller \"kylling\". Tom tekst giver tilfældige retter." },
                "maxMinutes": { "type": "integer", "description": "Højst så mange minutter i alt. Udelad, hvis tiden er ligegyldig." }
              },
              "required": ["query"]
            }
            """),
        Tool(SubmitTool,
            "Afleverer forslaget til ugen: én ret pr. dag, der skal udfyldes. Svarer OK, eller med de fejl, der skal rettes, før forslaget afleveres igen.",
            """
            {
              "type": "object",
              "properties": {
                "days": {
                  "type": "array",
                  "description": "Én linje pr. dag, der skal udfyldes.",
                  "items": {
                    "type": "object",
                    "properties": {
                      "date": { "type": "string", "description": "Dagen som ÅÅÅÅ-MM-DD." },
                      "id": { "type": "string", "description": "Rettens id præcis som i søgningen eller listen over retter til genbrug, fx \"mambeno:345\" eller \"bog:12\"." }
                    },
                    "required": ["date", "id"]
                  }
                }
              },
              "required": ["days"]
            }
            """),
    ];

    /// <summary>The JSON the wish review answers with: <c>{ "opfyldt": …, "problemer": [ … ] }</c> (<see cref="AiWishReview"/>).</summary>
    public static JsonSchemaDto ReviewSchema { get; } = new()
    {
        Name = "wish_review",
        Strict = true,
        Schema = Json("""
            {
              "type": "object",
              "properties": {
                "opfyldt": { "type": "boolean" },
                "problemer": { "type": "array", "items": { "type": "string" } }
              },
              "required": ["opfyldt", "problemer"],
              "additionalProperties": false
            }
            """),
    };

    /// <summary>
    /// The job: the week, the days to fill, what is already planned (main courses by title), how many people, the wishes, the dishes
    /// to reuse (<paramref name="reuseLines"/>, the least chosen first) and how many of them to take. When the family has switched the
    /// recipe book or Mambeno off, the search says where it looks. With <paramref name="ingredients"/> (what the family has and wants
    /// used) the task asks for dishes with them, and the dishes to reuse are at most <paramref name="reuseNeeded"/>, so the ingredients
    /// go first (<c>AiPlanValidation.Check</c> with <c>reuseAtMost</c>).
    /// </summary>
    public static string Task(
        DateOnly week,
        IReadOnlyList<DateOnly> days,
        IReadOnlyList<(DateOnly Date, string Title)> planned,
        int servings,
        string wish,
        int reuseNeeded,
        IReadOnlyList<string> reuseLines,
        bool searchBook = true,
        bool searchMambeno = true,
        string ingredients = "")
    {
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(planned);
        ArgumentNullException.ThrowIfNull(reuseLines);
        var monday = MealPlans.Rules.MealPlanRules.WeekStart(week);
        var text = new StringBuilder();
        text.AppendLine($"Planlæg aftensmad i uge {DanishFormatHelper.WeekNumber(monday)} ({Iso(monday)} til {Iso(monday.AddDays(6))}).");
        text.AppendLine($"Der laves mad til {servings} {(servings == 1 ? "person" : "personer")}.");
        text.AppendLine();
        text.AppendLine($"Dage, der skal have en hovedret ({days.Count}):");
        foreach (var day in days)
        {
            text.AppendLine($"- {AiPlanValidation.Day(day, lower: true)}");
        }

        if (planned.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("Allerede planlagt i ugen (skal ikke ændres, men tæller med i variationen og ønskerne):");
            foreach (var (date, title) in planned.OrderBy(p => p.Date))
            {
                text.AppendLine($"- {AiPlanValidation.Day(date, lower: true)}: {title}");
            }
        }

        text.AppendLine();
        text.AppendLine(string.IsNullOrWhiteSpace(wish)
            ? "Familien har ingen særlige ønsker."
            : $"Familiens ønsker:\n{wish.Trim()}");

        var hasIngredients = !string.IsNullOrWhiteSpace(ingredients);
        if (hasIngredients)
        {
            text.AppendLine();
            text.AppendLine("Råvarer, familien har og gerne vil have brugt i ugens retter:");
            text.AppendLine(ingredients.Trim());
            text.AppendLine("Find retter, hvor råvarerne er blandt ingredienserne: hver råvare i mindst én ret. Er der flere råvarer end dage, så brug flere råvarer i samme ret.");
        }

        text.AppendLine();
        var newDishes = Math.Max(0, days.Count - reuseNeeded);
        if (reuseNeeded > 0 && hasIngredients)
        {
            text.AppendLine($"Retter til genbrug: tag op til {reuseNeeded} fra listen (familien har fået dem før, de sjældneste øverst). Råvarerne går forud, så tag færre, hvis det skal til for at bruge dem:");
            foreach (var line in reuseLines)
            {
                text.AppendLine($"- {line}");
            }

            text.AppendLine();
            text.AppendLine(newDishes > 0
                ? $"Find mindst {newDishes} {(newDishes == 1 ? "ny ret" : "nye retter")} med search_recipes, og flere, hvis det skal til for at bruge råvarerne."
                : "Søg efter retter med råvarerne med search_recipes, og tag dem i stedet for retter fra listen, hvis det skal til for at bruge råvarerne.");
        }
        else if (reuseNeeded > 0)
        {
            text.AppendLine($"Retter til genbrug: tag præcis {reuseNeeded} fra listen (familien har fået dem før, de sjældneste øverst):");
            foreach (var line in reuseLines)
            {
                text.AppendLine($"- {line}");
            }

            text.AppendLine();
            text.AppendLine(newDishes > 0
                ? $"Find {newDishes} {(newDishes == 1 ? "ny ret" : "nye retter")} til resten af dagene med search_recipes."
                : "Alle dagene skal have en ret fra listen. Du behøver ikke at søge.");
        }
        else
        {
            text.AppendLine($"Ingen retter til genbrug: find {newDishes} {(newDishes == 1 ? "ny ret" : "nye retter")} med search_recipes.");
        }

        if ((newDishes > 0 || hasIngredients) && searchBook != searchMambeno)
        {
            text.AppendLine(searchBook
                ? "search_recipes søger kun i familiens opskriftsbog: familien har valgt Mambeno fra."
                : "search_recipes søger kun hos Mambeno: familien har valgt opskriftsbogen fra.");
        }

        text.Append("Kald submit_plan, når hver dag har en ret.");
        return text.ToString();
    }

    /// <summary>The answer to a search: a header and a line per dish, or what to try instead.</summary>
    public static string SearchResult(string query, IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var what = string.IsNullOrWhiteSpace(query) ? "uden ord" : $"»{query.Trim()}«";
        return lines.Count == 0
            ? $"{SearchHeader} {what}: ingen retter, der kan bruges. Prøv et andet ord, eller søg uden ord."
            : $"{SearchHeader} {what} ({lines.Count} retter):\n" + string.Join("\n", lines.Select(l => "- " + l));
    }

    /// <summary>The answer when the proposal breaks the rules (<see cref="AiPlanValidation"/>).</summary>
    public static string Rejected(IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return "Forslaget blev afvist:\n" + string.Join("\n", errors.Distinct().Select(e => "- " + e))
            + "\nRet fejlene, og aflever hele ugen igen med submit_plan.";
    }

    /// <summary>
    /// The answer when the proposal keeps the rules, but not the family's wishes, or does not use the ingredients they wanted used
    /// (<paramref name="wishes"/> and <paramref name="ingredients"/>: what the job had).
    /// </summary>
    public static string WishesNotMet(IReadOnlyList<string> problems, bool wishes = true, bool ingredients = false)
    {
        ArgumentNullException.ThrowIfNull(problems);
        var list = problems.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => "- " + p.Trim()).ToList();
        var what = !ingredients ? "men ikke familiens ønsker"
            : wishes ? "men ikke familiens ønsker og råvarer"
            : "men bruger ikke alle familiens råvarer";
        return $"Forslaget overholder reglerne, {what}:\n"
            + (list.Count > 0 ? string.Join("\n", list) : "- Læs ønskerne igen.")
            + "\nSøg efter retter, der passer bedre, og aflever hele ugen igen med submit_plan.";
    }

    public static string UnknownTool(string? name) =>
        $"Værktøjet »{name}« findes ikke. Brug search_recipes eller submit_plan.";

    /// <summary>
    /// The wish review's task: the wishes, the ingredients the family wants used, and the whole week's dinners (<paramref name="week"/>:
    /// a line per day). Either of the first two may be empty.
    /// </summary>
    public static string ReviewTask(string wish, IReadOnlyList<(DateOnly Date, string Line)> week, string ingredients = "")
    {
        ArgumentNullException.ThrowIfNull(week);
        var text = new StringBuilder();
        var hasWish = !string.IsNullOrWhiteSpace(wish);
        var hasIngredients = !string.IsNullOrWhiteSpace(ingredients);
        if (hasWish)
        {
            text.AppendLine("Familiens ønsker:");
            text.AppendLine(wish.Trim());
            text.AppendLine();
        }

        if (hasIngredients)
        {
            text.AppendLine("Råvarer, der skal bruges i ugens retter (hver i mindst én ret):");
            text.AppendLine(ingredients.Trim());
            text.AppendLine();
        }

        text.AppendLine("Ugens aftensmad:");
        foreach (var (date, line) in week.OrderBy(w => w.Date))
        {
            text.AppendLine($"- {AiPlanValidation.Day(date, lower: true)}: {line}");
        }

        text.AppendLine();
        var question = hasIngredients && !hasWish ? "Bruger ugen alle råvarerne?"
            : hasIngredients ? "Opfylder ugen ønskerne, og bruger den alle råvarerne?"
            : "Opfylder ugen ønskerne?";
        text.Append(question);
        text.Append(""" Svar med {"opfyldt": true eller false, "problemer": [korte danske sætninger om det, der mangler]}.""");
        return text.ToString();
    }

    /// <summary>
    /// The conversation within <paramref name="maxCharacters"/>: the oldest search results (all but the last two) are shortened to
    /// <see cref="CompactedSearch"/> until it fits. The messages stay where they are, so every tool call keeps its answer, and the
    /// task is never shortened.
    /// </summary>
    public static List<ChatMessage> Compact(IReadOnlyList<ChatMessage> messages, int maxCharacters)
    {
        ArgumentNullException.ThrowIfNull(messages);
        var result = messages.ToList();
        var size = result.Sum(Size);
        var searches = result.Select((message, index) => (message, index))
            .Where(m => m.message.Role == "tool" && m.message.Text is { } text && text.StartsWith(SearchHeader, StringComparison.Ordinal) && text != CompactedSearch)
            .Select(m => m.index)
            .ToList();

        foreach (var index in searches.Take(Math.Max(0, searches.Count - 2)))
        {
            if (size <= maxCharacters)
            {
                break;
            }

            var shortened = result[index] with { Content = CompactedSearch };
            size += Size(shortened) - Size(result[index]);
            result[index] = shortened;
        }

        return result;
    }

    private static int Size(ChatMessage message) =>
        (message.Text?.Length ?? 0) + (message.ToolCalls?.Sum(c => (c.Function?.Arguments?.Length ?? 0) + (c.Function?.Name?.Length ?? 0)) ?? 0);

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static ToolDefinition Tool(string name, string description, string parameters) => new()
    {
        Type = "function",
        Function = new FunctionDefinition { Name = name, Description = description, Parameters = Json(parameters) },
    };

    // A JsonElement is written as it is: the service's snake_case naming would turn "additionalProperties" into something else.
    private static JsonElement Json(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
