using System.Collections.Concurrent;
using System.Text.Json;
using Sholto.Interface.Mcp.Dispatch;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Endpoint;

/// <summary>Records each call and answers it with <see cref="Answer"/>.</summary>
public sealed class FakeToolRunner : IToolRunner
{
    public ConcurrentQueue<(string Name, JsonElement Arguments)> Calls { get; } = new();

    public Func<Task<ToolResult>> Answer { get; set; } = () => Task.FromResult(new ToolResult(false, "{}"));

    public void Start()
    {
    }

    public Task<ToolResult> RunAsync(string name, JsonElement arguments, CancellationToken cancel)
    {
        Calls.Enqueue((name, arguments));
        return Answer();
    }

    public void Dispose()
    {
    }
}
