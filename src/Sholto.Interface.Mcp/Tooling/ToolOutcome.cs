namespace Sholto.Interface.Mcp.Tooling;

/// <summary>What a tool's <see cref="IMcpTool.Invoke"/> hands back: a finished answer, or how to finish it once the app
/// has caught up. App thread only.</summary>
public sealed class ToolOutcome
{
    /// <summary>Finished now.</summary>
    public ToolOutcome(ToolResult result) => Result = result;

    /// <summary>Finished after <see cref="McpOptions.SettleFrames"/> frame ticks.</summary>
    public ToolOutcome(Func<ToolResult> then) => Then = _ => then();

    /// <summary>Polled each frame tick after the settle frames: <paramref name="then"/> gets true once
    /// <paramref name="ready"/> is true, or false when <paramref name="timeout"/> passes first.</summary>
    public ToolOutcome(Func<bool> ready, TimeSpan timeout, Func<bool, ToolResult> then)
    {
        Ready = ready;
        Timeout = timeout;
        Then = then;
    }

    /// <summary>The answer, when the call is already finished; otherwise null.</summary>
    public ToolResult? Result { get; }

    /// <summary>The condition waited for; null when there is none.</summary>
    public Func<bool>? Ready { get; }

    /// <summary>How long <see cref="Ready"/> may take.</summary>
    public TimeSpan Timeout { get; }

    /// <summary>Makes the answer of an unfinished call; null when <see cref="Result"/> is set.</summary>
    public Func<bool, ToolResult>? Then { get; }
}
