using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Moves the playhead to a memory cue, or to a saved loop, which it also starts.</summary>
public sealed class JumpToMemoryCueTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IPlayheadLanding landing, IOptions<McpOptions> options) : IMcpTool
{
    private const string Name = "jump_to_memory_cue";

    /// <summary>Two loop edges this close are the same edge: a running loop's are rounded to whole samples.</summary>
    private const double SameEdgeSeconds = 1e-3;

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "id": { "type": "integer", "description": "The id of a memory cue or a saved loop on this deck, from get_state's memory_cues or saved_loops." },
            "while_playing": { "type": "boolean", "description": "Set to true to jump even though the deck is playing. Default false." }
          },
          "required": ["deck", "id"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly IPlayheadLanding _landing = landing;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Move the deck's playhead to a memory cue or a saved loop. A saved loop also starts looping. A stopped deck stays stopped " +
        "and a playing deck plays on from there. Jumping on a playing deck cuts what the audience hears, so it needs while_playing: true.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var id = arguments.MemoryPointId();
        var whilePlaying = arguments.Flag("while_playing");

        var state = _snapshot.Deck(deck);
        if (!state.IsLoaded || state.MemoryPointWith(id) is not { } point) return new ToolOutcome(_replies.Error(state.NoMemoryPointWith(id)));
        if (state.IsPlaying && !whilePlaying)
            return new ToolOutcome(_replies.Error(
                $"deck {deck + 1} is playing and a jump would cut what is heard; call it again with while_playing: true"));

        _sender.Send(new CallMemoryPoint(deck, id, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => HasLanded(deck, point), TimeSpan.FromSeconds(_options.SeekWaitSeconds), reached => Answer(deck, point, reached));
    }

    private bool HasLanded(int deck, MemoryPoint point) => point.EndSec is { } end
        ? _landing.HasLandedInLoop(deck, point.StartSec, end)
        : _landing.HasLanded(deck, point.StartSec);

    private ToolResult Answer(int deck, MemoryPoint point, bool reached)
    {
        if (!reached)
            return _replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"the playhead did not reach {point.KindName()} {point.Id} within {_options.SeekWaitSeconds} s"));
        if (point.EndSec is not { } end) return _replies.Deck(deck, $"at memory cue {point.Id}");
        // The app moves the playhead even when it could not start the loop.
        return IsLooping(deck, point.StartSec, end)
            ? _replies.Deck(deck, $"at saved loop {point.Id}, looping")
            : _replies.Error($"the playhead moved to saved loop {point.Id} but the loop did not start; " +
                "loops need the track's stems, which may not be loaded yet");
    }

    private bool IsLooping(int deck, double start, double end) =>
        _snapshot.Deck(deck).Loop is { Active: true } running
        && Math.Abs(running.StartSec - start) <= SameEdgeSeconds && Math.Abs(running.EndSec - end) <= SameEdgeSeconds;
}
