namespace web.Managers.MealPlanAi.Dtos;

/// <summary>
/// What AI may reuse in a week, and what it may not use at all (<c>AiReuse.Plan</c>). The title sets hold titles as the book compares
/// them (<c>Inspiration.TitleKey</c>), so a dish from Mambeno with the title of one in the book is the same dish.
/// </summary>
public sealed record AiReusePlan
{
    /// <summary>How many of the empty days AI must fill with a dish from <see cref="Offered"/>.</summary>
    public int Needed { get; init; }

    /// <summary>The week's main courses (days) that are already dishes from the 12 weeks – they count towards Genbrug.</summary>
    public int AlreadyReused { get; init; }

    /// <summary>The dishes AI chooses the reused ones from: the least chosen first.</summary>
    public IReadOnlyList<AiReuseCandidate> Offered { get; init; } = [];

    /// <summary>How many dishes from the 12 weeks could be reused at all (not on the meal plan from last week to the week after).</summary>
    public int Available { get; init; }

    /// <summary>Dishes on the meal plan from last week's Monday to the end of the week after: never suggested.</summary>
    public IReadOnlySet<AiDishKey> TakenKeys { get; init; } = new HashSet<AiDishKey>();

    /// <inheritdoc cref="TakenKeys"/>
    public IReadOnlySet<string> TakenTitles { get; init; } = new HashSet<string>();

    /// <summary>Dishes from the 12 weeks: only suggested as one of the <see cref="Offered"/> ones.</summary>
    public IReadOnlySet<AiDishKey> RecentKeys { get; init; } = new HashSet<AiDishKey>();

    /// <inheritdoc cref="RecentKeys"/>
    public IReadOnlySet<string> RecentTitles { get; init; } = new HashSet<string>();
}
