namespace web.Managers.FamilyLists.Dtos;

/// <summary>What a new list starts with (see <see cref="Rules.ListTemplates"/>).</summary>
public enum ListTemplate
{
    /// <summary>"Tom liste": one checklist.</summary>
    Empty,

    /// <summary>"Fest": guests, menu and shopping.</summary>
    Party,

    /// <summary>"Julegaver": a gift list.</summary>
    Gifts,

    /// <summary>"Ønskeliste": a wish list.</summary>
    Wishes,

    /// <summary>"Projekt": tasks and materials.</summary>
    Project,
}
