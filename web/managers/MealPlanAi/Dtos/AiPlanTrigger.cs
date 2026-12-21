namespace web.Managers.MealPlanAi.Dtos;

/// <summary>Who asked AI to fill a week.</summary>
public enum AiPlanTrigger
{
    /// <summary>Sunday morning's run (AI-autoforslag).</summary>
    Sunday,

    /// <summary>The AI button on Madplan.</summary>
    Button,
}
