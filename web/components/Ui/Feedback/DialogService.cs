namespace web.Components.Ui;

/// <summary>
/// Imperative confirmation dialogs: <c>if (await Dialogs.ConfirmAsync(...)) { ... }</c>.
/// Use sparingly – prefer doing the action and offering "Fortryd" (see IToastService.Undoable).
/// </summary>
public sealed class DialogService
{
    private TaskCompletionSource<bool>? pending;

    internal ConfirmOptions? Current { get; private set; }

    internal event Action? Changed;

    public Task<bool> ConfirmAsync(ConfirmOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Only one question at a time – a new one cancels the old.
        pending?.TrySetResult(false);
        pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Current = options;
        Changed?.Invoke();
        return pending.Task;
    }

    /// <summary>Closes any open confirmation as "cancelled" – used when the screen goes idle.</summary>
    public void CloseAll() => Resolve(false);

    internal void Resolve(bool confirmed)
    {
        var completion = pending;
        if (completion is null)
        {
            return;
        }

        pending = null;
        Current = null;
        Changed?.Invoke();
        completion.TrySetResult(confirmed);
    }
}
