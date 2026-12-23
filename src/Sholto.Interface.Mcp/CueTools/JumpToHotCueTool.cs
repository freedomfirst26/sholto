using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Moves the playhead to a saved hot cue. It seeks rather than pressing the pad: a press on an empty pad would
/// save a cue there, and a press on a stopped deck would start it.</summary>
public sealed class JumpToHotCueTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies, IOptions<McpOptions> options) : IMcpTool
{
    private const string Name = "jump_to_hot_cue";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "pad": { "type": "integer", "minimum": 1, "maximum": 8, "description": "The hot cue pad, 1 to 8. It must hold a cue." },
            "while_playing": { "type": "boolean", "description": "Set to true to jump even though the deck is playing. Default false." }
          },
          "required": ["deck", "pad"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Move the deck's playhead to a saved hot cue. A stopped deck stays stopped and a playing deck plays on from there. " +
        "Jumping on a playing deck cuts what the audience hears, so it needs while_playing: true.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var pad = arguments.Pad();
        var whilePlaying = arguments.Flag("while_playing");

        if (_snapshot.Deck(deck).HotCueOn(pad) is not { } cue)
            return new ToolOutcome(_replies.Error($"pad {pad + 1} has no cue"));
        if (_snapshot.Deck(deck).IsPlaying && !whilePlaying)
            return new ToolOutcome(_replies.Error(
                $"deck {deck + 1} is playing and a jump would cut what is heard; call it again with while_playing: true"));

        _sender.Send(new SeekDeck(deck, cue.PositionSec, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => HasLanded(deck, cue.PositionSec), TimeSpan.FromSeconds(_options.SeekWaitSeconds), reached => reached
            ? _replies.Deck(deck, $"at hot cue {pad + 1}")
            : _replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"the playhead did not reach hot cue {pad + 1} within {_options.SeekWaitSeconds} s")));
    }

    // A playing deck has already moved on past the cue by the time it is looked at, by at most the wait itself.
    private bool HasLanded(int deck, double target)
    {
        var state = _snapshot.Deck(deck);
        var past = state.Frame.PlaybackSeconds - target;
        var playedOn = state.IsPlaying ? _options.SeekWaitSeconds * Math.Max(1, state.Frame.PlaybackSpeed) : 0;
        return past >= -_options.SeekToleranceSeconds && past <= _options.SeekToleranceSeconds + playedOn;
    }
}
