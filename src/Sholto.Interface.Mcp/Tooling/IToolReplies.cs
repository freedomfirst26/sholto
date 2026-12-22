using System.Text.Json;

namespace Sholto.Interface.Mcp.Tooling;

/// <summary>Renders replies from the snapshot. Deck arguments are 0 or 1; the JSON shows 1 or 2.</summary>
public interface IToolReplies
{
    ToolResult State();

    ToolResult Deck(int deck);

    ToolResult Deck(int deck, string note);

    ToolResult Mixer();

    ToolResult Effects();

    ToolResult Transition();

    /// <summary>An error result: <c>{"error": message}</c>.</summary>
    ToolResult Error(string message);

    /// <summary>A reply of the caller's own: <paramref name="write"/> writes the members, the object itself is opened and
    /// closed for it.</summary>
    ToolResult Body(Action<Utf8JsonWriter> write);
}
