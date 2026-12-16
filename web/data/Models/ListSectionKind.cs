namespace web.Data.Models;

/// <summary>What a section of a list holds. Decides the items' statuses and fields. Fixed once the section exists.</summary>
public enum ListSectionKind
{
    /// <summary>"Tjekliste": things to do or buy, each open or done.</summary>
    Checklist,

    /// <summary>"Gæster": who is invited, how many they are and whether they come.</summary>
    Guests,

    /// <summary>"Gaver": presents with recipient, price and idea → bought → wrapped.</summary>
    Gifts,

    /// <summary>"Ønsker": a wish list. No status, so nothing on it can give a present away.</summary>
    Wishes,
}
