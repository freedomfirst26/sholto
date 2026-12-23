namespace Sholto.Interface.Mcp.Tooling;

/// <summary>A tool was called with arguments it cannot use; the message names the field and is shown to the caller.</summary>
public sealed class ToolArgumentException(string message) : Exception(message);
