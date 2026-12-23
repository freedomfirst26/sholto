using System.Collections.Concurrent;
using Sholto.McpBridge.Connection;

namespace Sholto.McpBridge.Tests.Doubles;

/// <summary>Answers list requests from <see cref="Lists"/> in order, repeating the last one, and every call with
/// <see cref="CallReply"/>.</summary>
internal sealed class FakeAppClient(params AppReply[] lists) : IAppClient
{
    private int _listed;

    public IReadOnlyList<AppReply> Lists { get; } = lists;

    public AppReply CallReply { get; init; } = Unreachable();

    public ConcurrentQueue<(string Name, string Arguments)> Calls { get; } = new();

    public int Listed => Volatile.Read(ref _listed);

    public static AppReply Unreachable() => new(false, null, false, null, null);

    public static AppReply Listing(params string[] names) =>
        new(true, [.. names.Select(name => new AppTool(name, $"about {name}", """{"type":"object","properties":{"deck":{"type":"integer"}}}""", false, false))], false, null, null);

    public Task<AppReply> ListAsync(CancellationToken cancel) =>
        Task.FromResult(Lists[Math.Min(Interlocked.Increment(ref _listed), Lists.Count) - 1]);

    public Task<AppReply> CallAsync(string name, string argumentsJson, CancellationToken cancel)
    {
        Calls.Enqueue((name, argumentsJson));
        return Task.FromResult(CallReply);
    }
}
