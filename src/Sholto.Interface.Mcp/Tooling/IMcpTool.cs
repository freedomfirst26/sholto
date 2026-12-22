namespace Sholto.Interface.Mcp.Tooling;

/// <summary>One tool Claude can call.</summary>
public interface IMcpTool
{
    ToolDescriptor Descriptor { get; }

    /// <summary>Runs on the app thread: sends Commands and reads the snapshot. Throws
    /// <see cref="ToolArgumentException"/> for bad arguments.</summary>
    ToolOutcome Invoke(ToolArguments arguments);
}
