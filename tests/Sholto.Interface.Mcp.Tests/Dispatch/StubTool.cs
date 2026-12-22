using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Dispatch;

/// <summary>A tool whose behaviour the test supplies; counts how often it was invoked.</summary>
public sealed class StubTool(string name, Func<ToolArguments, ToolOutcome> invoke) : IMcpTool
{
    private readonly Func<ToolArguments, ToolOutcome> _invoke = invoke;

    public ToolDescriptor Descriptor { get; } = new(name, "", "{}");

    public int Invocations { get; private set; }

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        Invocations++;
        return _invoke(arguments);
    }
}
