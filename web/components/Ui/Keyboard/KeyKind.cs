namespace web.Components.Ui;

public enum KeyKind
{
    Character,
    Space,
    Shift,
    Backspace,
    Enter,

    /// <summary>Switches layer, e.g. letters ↔ symbols.</summary>
    Layer,
    CursorLeft,
    CursorRight,

    /// <summary>Empty space in a row.</summary>
    Spacer,
}
