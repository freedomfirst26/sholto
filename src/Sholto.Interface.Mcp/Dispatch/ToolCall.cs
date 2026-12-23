using System.Text.Json;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Dispatch;

/// <summary>One call on its way through the <see cref="ToolRunner"/>. Everything but <see cref="Answer"/> and
/// <see cref="Abandoned"/> is touched on the app thread only.</summary>
internal sealed class ToolCall(string name, JsonElement arguments)
{
    private volatile bool _abandoned;

    public string Name { get; } = name;

    public JsonElement Arguments { get; } = arguments;

    /// <summary>The caller's answer. Its continuations never run on the app thread.</summary>
    public TaskCompletionSource<ToolResult> Answer { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>True once the caller has stopped waiting: the call must not start, or be polled, any more.</summary>
    public bool Abandoned => _abandoned;

    /// <summary>What the tool still waits for.</summary>
    public ToolOutcome? Outcome { get; set; }

    /// <summary>Frame ticks left, counting the one that first evaluates the outcome.</summary>
    public int TicksLeft { get; set; }

    /// <summary>Frame-clock time at which the outcome's wait ends.</summary>
    public DateTime Deadline { get; set; }

    /// <summary>Any thread.</summary>
    public void Abandon() => _abandoned = true;
}
