namespace web.Components.Ui;

/// <summary>A toast currently on screen. Created by <see cref="IToastService"/>.</summary>
public sealed class Toast
{
    internal Toast(ToastOptions options, TimeSpan? duration)
    {
        Level = options.Level;
        Title = options.Title;
        Message = options.Message;
        Action = options.Action;
        Key = options.Key;
        Duration = duration;
    }

    public Guid Id { get; } = Guid.NewGuid();

    public ToastLevel Level { get; }

    public string Title { get; }

    public string? Message { get; }

    public ToastAction? Action { get; }

    public string? Key { get; }

    /// <summary>Total display time. null = stays until closed.</summary>
    public TimeSpan? Duration { get; }

    /// <summary>How many times the same message was shown in a row ("×3").</summary>
    public int Occurrences { get; internal set; } = 1;

    public bool IsPaused { get; internal set; }

    /// <summary>Changes whenever the countdown (re)starts – lets the UI restart its progress bar.</summary>
    public int Generation { get; internal set; }

    /// <summary>Time left when the current countdown started.</summary>
    public TimeSpan RemainingAtStart { get; internal set; }

    internal ITimer? Timer { get; set; }

    internal DateTimeOffset DueAt { get; set; }

    internal TimeSpan PausedRemaining { get; set; }
}
