using System.Text.Json;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Replies;

/// <summary>Replies rendered from the snapshot. Skeleton: every reply is an empty object.</summary>
public sealed class ToolReplies(IAppSnapshot snapshot) : IToolReplies
{
    private readonly IAppSnapshot _snapshot = snapshot;

    public ToolResult State() => new(false, "{}");

    public ToolResult Deck(int deck) => new(false, "{}");

    public ToolResult Deck(int deck, string note) => new(false, "{}");

    public ToolResult Mixer() => new(false, "{}");

    public ToolResult Effects() => new(false, "{}");

    public ToolResult Transition() => new(false, "{}");

    public ToolResult Error(string message) => new(true, "{}");

    public ToolResult Body(Action<Utf8JsonWriter> write) => new(false, "{}");
}
