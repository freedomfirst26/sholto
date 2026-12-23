namespace Sholto.McpBridge.Connection;

/// <summary>One tool the app offers. <paramref name="InputSchema"/> is a JSON Schema object as text.</summary>
public sealed record AppTool(string Name, string Description, string InputSchema, bool ReadOnly, bool Destructive);
