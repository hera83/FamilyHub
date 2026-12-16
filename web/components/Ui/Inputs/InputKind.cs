namespace web.Components.Ui;

/// <summary>What kind of text a <see cref="HubTextField"/> takes. Decides the on-screen keyboard layout.</summary>
public enum InputKind
{
    /// <summary>Free text, sentence case.</summary>
    Text,

    /// <summary>Names – capital letter on every word.</summary>
    Name,
    Search,
    Email,
    Url,
    Phone,

    /// <summary>Whole numbers – compact number pad. Prefer NumberStepper for small counts.</summary>
    Number,

    /// <summary>Decimal numbers with Danish comma – number pad.</summary>
    Decimal,

    /// <summary>Several lines – notes. Enter makes a new line.</summary>
    Multiline,

    /// <summary>A password – hidden while typed, with an eye button that shows it. No capital letter, nothing remembered.</summary>
    Password,
}
