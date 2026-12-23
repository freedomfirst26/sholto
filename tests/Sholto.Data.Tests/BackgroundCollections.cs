namespace Sholto.Data.Tests;

/// <summary>Keeps background garbage collections running from another thread, over a heap big enough for each to take a while.</summary>
internal sealed class BackgroundCollections : IDisposable
{
    private readonly Thread _thread;
    private readonly int _before = GC.CollectionCount(2);
    private volatile bool _stop;

    public BackgroundCollections()
    {
        _thread = new Thread(Run) { IsBackground = true };
        _thread.Start();
    }

    public int Count => GC.CollectionCount(2) - _before;

    private void Run()
    {
        var random = new Random(1);
        var held = new object[200_000];
        while (!_stop)
        {
            for (var i = 0; i < 20_000; i++) held[random.Next(held.Length)] = new byte[100];
            GC.Collect(2, GCCollectionMode.Forced, blocking: false);
            Thread.Sleep(1);
        }
    }

    public void Dispose()
    {
        _stop = true;
        _thread.Join();
    }
}
