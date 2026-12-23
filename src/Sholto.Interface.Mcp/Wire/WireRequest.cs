using System.Text.Json;

namespace Sholto.Interface.Mcp.Wire;

/// <summary>One request line from the bridge. <paramref name="Op"/> is "list" or "call"; <paramref name="Arguments"/> is a
/// cloned JSON object.</summary>
public sealed record WireRequest(string Op, string Name, JsonElement Arguments);
