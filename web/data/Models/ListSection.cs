namespace web.Data.Models;

/// <summary>A part of a list ("Gæster", "Menu", "Indkøb") with its items. Deleted with its list.</summary>
public class ListSection : EntityBase
{
    public const int MaxNameLength = 40;

    public Guid ListId { get; set; }

    public string Name { get; set; } = string.Empty;

    public ListSectionKind Kind { get; set; }

    /// <summary>The order on the list, from 0.</summary>
    public int Position { get; set; }

    public List<ListItem> Items { get; set; } = [];
}
