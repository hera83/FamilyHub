namespace web.Components.Ui;

/// <summary>What keyboard.js reports about a focused text field.</summary>
public sealed class KeyboardFieldInfo
{
    /// <summary>text | email | url | phone | numeric | decimal.</summary>
    public string? Layout { get; init; }

    public bool Multiline { get; init; }

    /// <summary>The field's <c>enterkeyhint</c> attribute.</summary>
    public string? EnterKeyHint { get; init; }

    /// <summary>Custom Enter label from <c>data-osk-enter-label</c>, e.g. "Tilføj".</summary>
    public string? EnterLabel { get; init; }

    /// <summary>The field's label, aria-label or placeholder.</summary>
    public string? Label { get; init; }
}
