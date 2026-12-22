namespace Sholto.Interface.Mcp.Tooling;

/// <summary>What a client is told about a tool. <paramref name="InputSchema"/> is a JSON Schema object as text, written
/// as a const raw string in the tool class.</summary>
public sealed record ToolDescriptor(string Name, string Description, string InputSchema, bool ReadOnly = false, bool Destructive = false);
