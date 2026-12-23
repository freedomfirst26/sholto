namespace Sholto.McpBridge.Relay;

/// <summary>Notices Sholto starting, stopping or changing its tools.</summary>
public interface IReachabilityWatch
{
    /// <summary>Runs until cancelled; awaits <paramref name="listChanged"/> each time the tool list differs.</summary>
    Task RunAsync(Func<Task> listChanged, CancellationToken cancel);
}
