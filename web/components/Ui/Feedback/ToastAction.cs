namespace web.Components.Ui;

/// <summary>A single button on a toast, typically "Fortryd".</summary>
public sealed record ToastAction(string Label, Func<Task> Callback);
