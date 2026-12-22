using System.Text;
using System.Text.Json;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Doubles;

/// <summary>Records which reply was asked for (<c>"deck:0:note"</c>, <c>"mixer"</c>, ...) and answers <c>{}</c>.</summary>
public sealed class RecordingToolReplies : IToolReplies
{
    public List<string> Calls { get; } = [];

    /// <summary>The JSON object the last <see cref="Body"/> call wrote.</summary>
    public string? LastBody { get; private set; }

    public ToolResult State() => Record("state");

    public ToolResult Deck(int deck) => Record($"deck:{deck}");

    public ToolResult Deck(int deck, string note) => Record($"deck:{deck}:{note}");

    public ToolResult Mixer() => Record("mixer");

    public ToolResult Effects() => Record("effects");

    public ToolResult Transition() => Record("transition");

    public ToolResult Error(string message)
    {
        Calls.Add($"error:{message}");
        return new ToolResult(true, "{}");
    }

    public ToolResult Body(Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            write(writer);
            writer.WriteEndObject();
        }
        LastBody = Encoding.UTF8.GetString(stream.ToArray());
        return Record("body");
    }

    private ToolResult Record(string call)
    {
        Calls.Add(call);
        return new ToolResult(false, "{}");
    }
}
