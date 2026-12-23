using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Saves the running loop with the track, and names or colours it when asked.</summary>
public sealed class SetSavedLoopTool(IAppSnapshot snapshot, IToolReplies replies, IMemoryPointSaver saver) : IMcpTool
{
    private const string Name = "set_saved_loop";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "name": { "type": "string", "maxLength": 64, "description": "A short name for the loop, at most 64 characters. Leave out for none." },
            "colour": {
              "type": "string",
              "enum": ["pink", "red", "orange", "yellow", "green", "aqua", "blue", "purple"],
              "description": "The loop's colour. Leave out for the app's default, orange."
            }
          },
          "required": ["deck"],
          "additionalProperties": false
        }
        """;

    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly IMemoryPointSaver _saver = saver;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Save the deck's running loop with the track, optionally with a name and a colour, so that it can be called back later. " +
        "The reply gives its id. Start a loop with set_loop first.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var name = arguments.CueNameOrNull();
        var colour = arguments.CueColourOrNull();

        if (!_snapshot.Deck(deck).IsLoaded) return new ToolOutcome(_replies.Error($"deck {deck + 1} has no track loaded"));
        if (!_snapshot.Deck(deck).Loop.Active)
            return new ToolOutcome(_replies.Error($"deck {deck + 1} has no loop running; use set_loop first"));

        return _saver.Save(deck, name, colour, "this loop may already be saved", new Origin(InterfaceIds.Mcp, Name, "call", deck));
    }
}
