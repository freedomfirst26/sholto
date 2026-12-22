namespace Sholto.Interface.Mcp.Tooling;

/// <summary>A finished call's answer. <paramref name="Json"/> is one JSON object.</summary>
public sealed record ToolResult(bool IsError, string Json);
