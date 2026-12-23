using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Wire;

/// <summary>One reply line to the bridge; exactly one member is set. <paramref name="Error"/> is for protocol faults
/// only: a tool that fails is a <paramref name="Result"/>.</summary>
public sealed record WireReply(IReadOnlyList<ToolDescriptor>? Tools, ToolResult? Result, string? Error);
