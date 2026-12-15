namespace web.Components.Ui;

public sealed record ToastOptions
{
    public ToastLevel Level { get; init; } = ToastLevel.Info;

    /// <summary>Short headline – ideally 2–5 words.</summary>
    public required string Title { get; init; }

    /// <summary>Optional one-line explanation.</summary>
    public string? Message { get; init; }

    /// <summary>
    /// null = the standard for the level (see <see cref="ToastDefaults"/>).
    /// <see cref="Timeout.InfiniteTimeSpan"/> or zero = stays until closed.
    /// </summary>
    public TimeSpan? Duration { get; init; }

    public ToastAction? Action { get; init; }

    /// <summary>
    /// Toasts with the same key replace each other instead of stacking,
    /// e.g. "sync-status" or "keyboard-disabled".
    /// </summary>
    public string? Key { get; init; }
}
