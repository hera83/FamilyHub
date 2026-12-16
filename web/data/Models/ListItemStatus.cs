namespace web.Data.Models;

/// <summary>
/// An item's status. Which ones a section uses depends on its <see cref="ListSectionKind"/>:
/// checklist Open/Done, guests Pending/Coming/NotComing, gifts Idea/Bought/Wrapped, wishes Open.
/// </summary>
public enum ListItemStatus
{
    Open,
    Done,
    Pending,
    Coming,
    NotComing,
    Idea,
    Bought,
    Wrapped,
}
