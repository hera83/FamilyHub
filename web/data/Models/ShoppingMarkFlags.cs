namespace web.Data.Models;

/// <summary>Marks on a line of the shopping list for one week. Stored as text ("Done", "Done, Needed"). The numbers are the old madplan.db's.</summary>
[Flags]
public enum ShoppingMarkFlags
{
    None = 0,

    /// <summary>Crossed out: the family has it already, or it is bought.</summary>
    Done = 1,

    /// <summary>A staple that is running out. It goes on this week's list.</summary>
    Needed = 2,
}
