namespace web.Components.Ui;

public enum ButtonVariant
{
    /// <summary>The single most important action in a view. Max one per view.</summary>
    Primary,

    /// <summary>Other actions (default).</summary>
    Secondary,

    /// <summary>Low-emphasis actions: "Annuller", icon buttons, "Tilbage".</summary>
    Quiet,

    /// <summary>Destructive action in a confirmation dialog.</summary>
    Danger,
}
