using Microsoft.Playwright;

namespace web.Services.ClaimForm;

/// <summary>
/// The only way a request that is not a GET can leave the claim form's page: opened right before »Send« is pressed, for one POST to
/// the form's own address. One request passes, never a second. <see cref="Lock"/> closes it for good and tells whether nothing passed, so
/// »nothing was sent« is a fact and not a guess, also when a timeout and the press on »Send« happen at the same moment.
/// </summary>
internal sealed class ClaimFormSendGate
{
    private const int Closed = 0;
    private const int Opened = 1;
    private const int Passed = 2;
    private const int Locked = 3;

    private readonly TaskCompletionSource<IRequest> passed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<ClaimFormAnswer?> answered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile string? address;
    private int state = Closed;

    /// <summary>The request that passed. Completes when it does.</summary>
    public Task<IRequest> PassedRequest => passed.Task;

    /// <summary>The server's answer to the request that passed, or null when there was none. Completes when it is known.</summary>
    public Task<ClaimFormAnswer?> Answer => answered.Task;

    public void SetAnswer(ClaimFormAnswer? answer) => answered.TrySetResult(answer);

    public bool HasPassed => Volatile.Read(ref state) == Passed;

    /// <summary>Lets the next POST to <paramref name="formAddress"/> through. False when the gate is locked (or was opened before).</summary>
    public bool Open(string formAddress)
    {
        address = formAddress;
        return Interlocked.CompareExchange(ref state, Opened, Closed) == Closed;
    }

    /// <summary>True for the one request that may leave the page.</summary>
    public bool TryPass(IRequest request)
    {
        if (request.Method != "POST" || request.Url != address || Interlocked.CompareExchange(ref state, Passed, Opened) != Opened)
        {
            return false;
        }

        passed.TrySetResult(request);
        return true;
    }

    /// <summary>Closes the gate for good. True: nothing passed, and nothing ever will. False: the claim has already left the page.</summary>
    public bool Lock()
    {
        while (true)
        {
            var current = Volatile.Read(ref state);
            if (current == Passed)
            {
                return false;
            }

            if (Interlocked.CompareExchange(ref state, Locked, current) == current)
            {
                return true;
            }
        }
    }
}
