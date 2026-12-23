using System.Text.Json;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Dispatch;

/// <summary>Runs tool calls on the app thread and waits for their outcome.</summary>
public interface IToolRunner : IDisposable
{
    /// <summary>App thread.</summary>
    void Start();

    /// <summary>Any thread. Never throws for a tool's faults: they come back as error results.</summary>
    Task<ToolResult> RunAsync(string name, JsonElement arguments, CancellationToken cancel);
}
