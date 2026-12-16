namespace web.Data.Models;

/// <summary>A line in a section: a thing to buy, a guest, a present or a wish. Deleted with its section.</summary>
public class ListItem : EntityBase
{
    public const int MaxTextLength = 200;

    public const int MaxNoteLength = 1000;

    public const int MaxPersonLength = 40;

    public Guid SectionId { get; set; }

    public string Text { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    /// <summary>Who it is about, typed freely ("Mormor"). Empty when a family member is chosen or nobody.</summary>
    public string Person { get; set; } = string.Empty;

    /// <summary>A family member from the household (no foreign key, like the calendar and the school).</summary>
    public Guid? MemberId { get; set; }

    /// <summary>A price or cost in kroner. Null = none.</summary>
    public decimal? Amount { get; set; }

    /// <summary>How many people (guests). 1 for everything else.</summary>
    public int Count { get; set; } = 1;

    public ListItemStatus Status { get; set; }

    /// <summary>The order in the section, from 0.</summary>
    public int Position { get; set; }
}
