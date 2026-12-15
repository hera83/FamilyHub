namespace web.Components.Ui;

public sealed record ConfirmOptions
{
    /// <summary>A question: "Slet madplanen for uge 39?"</summary>
    public required string Title { get; init; }

    /// <summary>Consequence in one or two sentences.</summary>
    public string? Message { get; init; }

    /// <summary>The verb of the action, e.g. "Slet" – never just "OK".</summary>
    public string ConfirmText { get; init; } = "OK";

    public string CancelText { get; init; } = "Annuller";

    /// <summary>Shows the confirm button in the danger colour.</summary>
    public bool Destructive { get; init; }
}
