namespace web.Managers.FamilyLists.Dtos;

/// <summary>What opening a list gave.</summary>
public enum FamilyListOpenState
{
    /// <summary>The list does not exist (any more).</summary>
    NotFound,

    /// <summary>The list has a PIN code and this screen has no access: only name and date.</summary>
    Locked,

    /// <summary>The whole list.</summary>
    Open,
}
