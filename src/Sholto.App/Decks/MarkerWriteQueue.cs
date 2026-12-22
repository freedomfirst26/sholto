namespace Sholto.App.Decks;

/// <summary>See <see cref="IMarkerWriteQueue"/>. Called on the app thread only.</summary>
public sealed class MarkerWriteQueue : IMarkerWriteQueue
{
    public Task Pending { get; private set; } = Task.CompletedTask;

    public Task Enqueue(Func<Task> write)
    {
        var run = RunAfterAsync(Pending, write);
        Pending = SettleAsync(run);
        return run;
    }

    private async Task RunAfterAsync(Task previous, Func<Task> write)
    {
        await previous;   // never faults: every link is settled
        await write();
    }

    private async Task SettleAsync(Task run)
    {
        try
        {
            await run;
        }
        catch (Exception)
        {
            // The caller holds the same task and reports it; the queue only moves on.
        }
    }
}
