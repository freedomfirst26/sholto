using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Tooling;

/// <summary>A tool with a name and nothing behind it.</summary>
public sealed class StubTool(string name) : IMcpTool
{
    public ToolDescriptor Descriptor { get; } = new(name, "", "{}");

    public ToolOutcome Invoke(ToolArguments arguments) => new(new ToolResult(false, "{}"));
}
