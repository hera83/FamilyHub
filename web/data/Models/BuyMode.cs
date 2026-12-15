namespace web.Data.Models;

/// <summary>How a grocery goes on the shopping list. Stored as text. The numbers are the old madplan.db's.</summary>
public enum BuyMode
{
    /// <summary>The total the dishes need: "1,3 kg hakket oksekød".</summary>
    Total = 0,

    /// <summary>Whole packs: "2 l mælk", "2 × 250 g smør", "800 g + 500 g hakket oksekød".</summary>
    Packs = 1,
}
