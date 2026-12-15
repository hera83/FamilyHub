namespace web.Components.Ui;

/// <summary>Label and behaviour of the Enter key on the on-screen keyboard.</summary>
public enum EnterKey
{
    /// <summary>Chosen from the <see cref="InputKind"/>.</summary>
    Default,

    /// <summary>"Færdig" – closes the keyboard.</summary>
    Done,

    /// <summary>"Næste" – moves to the next field.</summary>
    Next,

    /// <summary>"Søg".</summary>
    Search,

    /// <summary>"Gå".</summary>
    Go,

    /// <summary>"Send".</summary>
    Send,

    /// <summary>↵ – new line / plain Enter.</summary>
    Enter,
}
