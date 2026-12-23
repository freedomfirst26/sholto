using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Saves a memory cue at the playhead, and names or colours it when asked.</summary>
public sealed class SetMemoryCueTool(IAppSnapshot snapshot, IToolReplies replies, IMemoryPointSaver saver) : IMcpTool
{
    private const string Name = "set_memory_cue";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "name": { "type": "string", "maxLength": 64, "description": "A short name for the cue, at most 64 characters. Leave out for none." },
            "colour": {
              "type": "string",
              "enum": ["pink", "red", "orange", "yellow", "green", "aqua", "blue", "purple"],
              "description": "The cue's colour. Leave out for the app's default, red."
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
        "Save a memory cue at the deck's playhead, optionally with a name and a colour. A track has as many as you like. " +
        "The app may snap it to the nearest beat; the reply gives its id and the saved time. Refused while a loop is running.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var name = arguments.CueNameOrNull();
        var colour = arguments.CueColourOrNull();

        if (!_snapshot.Deck(deck).IsLoaded) return new ToolOutcome(_replies.Error($"deck {deck + 1} has no track loaded"));
        // MEMORY saves the loop while one runs, and Claude asked for a cue.
        if (_snapshot.Deck(deck).Loop.Active)
            return new ToolOutcome(_replies.Error(
                $"deck {deck + 1} is looping, so this would save the loop; use set_saved_loop for that, or exit_loop first"));

        return _saver.Save(deck, name, colour, "this spot may already have a memory cue", new Origin(InterfaceIds.Mcp, Name, "call", deck));
    }
}
