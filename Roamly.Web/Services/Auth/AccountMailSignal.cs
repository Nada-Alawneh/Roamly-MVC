namespace Roamly.Web.Services.Auth;

// Wakes the email queue right after an account email is saved, so a person waiting for a code gets it at once.
public sealed class AccountMailSignal
{
    private readonly SemaphoreSlim signal = new(0, 1);

    public void Wake()
    {
        try { signal.Release(); }
        catch (SemaphoreFullException) { }
    }

    public Task WaitAsync(TimeSpan limit, CancellationToken ct) => signal.WaitAsync(limit, ct);
}
