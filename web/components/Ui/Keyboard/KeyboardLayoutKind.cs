namespace web.Components.Ui;

public enum KeyboardLayoutKind
{
    /// <summary>Danish letters with a number row – names, notes, search.</summary>
    Text,
    Email,
    Url,

    /// <summary>Compact number pad for whole numbers.</summary>
    Numeric,

    /// <summary>Number pad with Danish decimal comma.</summary>
    Decimal,
    Phone,
}
