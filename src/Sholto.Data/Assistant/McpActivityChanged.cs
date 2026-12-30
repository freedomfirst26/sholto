using Sholto.Data.Messaging;

namespace Sholto.Data.Assistant;

/// <summary>An MCP call started or all in-flight calls ended. Transient: no replay.</summary>
public readonly record struct McpActivityChanged(bool Active) : IEvent;
