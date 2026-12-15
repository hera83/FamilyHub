namespace web.Components.Ui;

/// <summary>When the on-screen keyboard is offered.</summary>
public enum KeyboardMode
{
    /// <summary>Shown when a text field is tapped with a finger on a touch screen (default).</summary>
    Auto,

    /// <summary>Shown whenever a text field gets focus, regardless of input device.</summary>
    Always,

    /// <summary>Never shown on this screen.</summary>
    Off,
}
