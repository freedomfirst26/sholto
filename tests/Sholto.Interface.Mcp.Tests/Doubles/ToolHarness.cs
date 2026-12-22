using System.Text.Json;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Doubles;

/// <summary>Shorthand for calling a tool in a test: arguments from JSON text, and an outcome finished without a runner.</summary>
public sealed class ToolHarness
{
    public ToolArguments Args(string json)
    {
        using var document = JsonDocument.Parse(json);
        return new ToolArguments(document.RootElement.Clone());
    }

    /// <summary>The outcome's result, or what it makes of <paramref name="ready"/> (false: its wait timed out).</summary>
    public ToolResult Finish(ToolOutcome outcome, bool ready = true) => outcome.Result ?? outcome.Then!(ready);
}
