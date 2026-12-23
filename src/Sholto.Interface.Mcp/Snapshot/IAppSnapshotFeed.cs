namespace Sholto.Interface.Mcp.Snapshot;

/// <summary>Keeps the snapshot current. App thread: <see cref="Start"/> subscribes, Dispose unsubscribes.</summary>
public interface IAppSnapshotFeed : IDisposable
{
    void Start();
}
