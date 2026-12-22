using web.Components.Ui;
using web.Extensions;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlanAi.Rules;
using web.Managers.MealPlans.Rules;

namespace web.Components.MealPlan;

/// <summary>
/// The AI button on Madplan: its label (also the reason it cannot be used, for a screen reader), the line under the week's title while
/// AI works, the dialog it opens (the ingredients the family wants used), and the toast when it is done. Pure functions – unit-tested.
/// </summary>
public static class AiButtonLook
{
    /// <summary>The button's label and tooltip, and why it cannot be used: the week is over, or it has no empty days left.</summary>
    public static string Label(bool planning, bool weekOver, int daysToFill) =>
        planning ? "AI udfylder ugen"
        : weekOver ? "Udfyld tomme dage med AI. Ugen er gået."
        : daysToFill == 0 ? "Udfyld tomme dage med AI. Ugen har ingen tomme dage tilbage."
        : $"Udfyld {Days(daysToFill, "tom dag", "tomme dage")} med AI";

    /// <summary>The week can be filled: it is not being filled already, and it has days to fill (<c>AiPlanDays.ToFill</c>).</summary>
    public static bool CanFill(bool planning, int daysToFill) => !planning && daysToFill > 0;

    /// <summary>
    /// The line under the week's title while AI fills it – on every screen showing the week, also for Sunday's run: "AI finder retter
    /// til 4 dage: søger efter retter." Null when the week is not being filled. <paramref name="running"/> is the agent's status when it
    /// works on this week, otherwise the week waits in the queue.
    /// </summary>
    public static string? ProgressText(bool planning, AiPlanStatus? running, int daysToFill)
    {
        if (!planning)
        {
            return null;
        }

        if (running is null)
        {
            return "AI går i gang med ugen om lidt.";
        }

        var dishes = daysToFill > 0 ? $"AI finder retter til {Days(daysToFill, "dag", "dage")}" : "AI finder retter";
        return MealPlanAiRules.PhaseText(running.Phase) is { } phase
            ? $"{dishes}: {char.ToLower(phase[0], DanishFormatHelper.Culture)}{phase[1..]}."
            : $"{dishes}.";
    }

    /// <summary>The title of the dialog the AI button opens: "Udfyld uge 2 med AI".</summary>
    public static string DialogTitle(DateOnly week) =>
        $"Udfyld {MealPlanRules.WeekTitle(week).ToLower(DanishFormatHelper.Culture)} med AI";

    /// <summary>The line in the dialog about what AI fills: "AI finder aftensmad til 4 tomme dage. …".</summary>
    public static string DialogText(int daysToFill) =>
        (daysToFill == 1 ? "AI finder aftensmad til 1 tom dag." : $"AI finder aftensmad til {daysToFill} tomme dage.")
        + " Dage, I selv har udfyldt, bliver ikke rørt.";

    /// <summary>The info toast when the week was asked for on another screen while the dialog was open.</summary>
    public const string AlreadyPlanningText = "AI er allerede i gang med ugen";

    /// <summary>The toast when the screen's own request is done: what AI did, or why it could not.</summary>
    public static (ToastLevel Level, string Title, string? Message) Result(AiPlanOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        if (outcome.Problem is { } problem)
        {
            return (ToastLevel.Error, "AI kunne ikke udfylde ugen", MealPlanAiRules.ProblemText(problem));
        }

        var saved = outcome.Saved.Count;
        if (saved > 0)
        {
            return (ToastLevel.Success, $"AI har udfyldt {Days(saved, "dag", "dage")}", MealPlanAiRules.NotMetText(outcome));
        }

        return outcome.Days == 0
            ? (ToastLevel.Info, "Ugen havde ingen tomme dage", null)
            : (ToastLevel.Info, "Dagene var allerede udfyldt", "I nåede selv at sætte retter på, mens AI arbejdede.");
    }

    /// <summary>
    /// After "Fortryd": null when all of AI's dishes were taken away (the week shows it), otherwise why some stayed – the family had
    /// changed, moved or removed them since.
    /// </summary>
    public static string? UndoneText(int removed, int saved) =>
        removed >= saved ? null
        : removed == 0 ? "AI's retter var allerede ændret"
        : $"{removed} af AI's {saved} retter er fjernet. Resten var ændret";

    private static string Days(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";
}
