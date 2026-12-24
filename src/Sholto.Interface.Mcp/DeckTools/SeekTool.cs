using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;
using Sholto.Music;

namespace Sholto.Interface.Mcp.DeckTools;

/// <summary>Moves a deck's playhead to a time or to a bar of its beat grid. A playing deck is moved only when the caller
/// says so, because that is heard.</summary>
public sealed class SeekTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : IMcpTool
{
    // Sanity bounds on the input, repeated in the schema; the track's own length is the real limit.
    private const double MaxSeconds = 36000;
    private const int MaxBar = 100000;

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck to move: 1 (left) or 2 (right)." },
            "seconds": { "type": "number", "minimum": 0, "maximum": 36000, "description": "Where to go, in seconds from the start of the track (0 = the start). Past the end means the end. Give this or bar, not both." },
            "bar": { "type": "integer", "minimum": 0, "maximum": 100000, "description": "Where to go, in bars of 4 beats counted from the first downbeat (0 = the first downbeat). Give this or seconds, not both." },
            "while_playing": { "type": "boolean", "description": "Must be true to move a deck that is playing: the audience hears the jump. Default false." }
          },
          "required": ["deck"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("seek",
        "Move a deck's playhead to a time in seconds or to a bar of the track. Give exactly one of seconds or bar.", Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var seconds = arguments.NumberOrNull("seconds", 0, MaxSeconds);
        var bar = arguments.WholeOrNull("bar", 0, MaxBar);
        var whilePlaying = arguments.Flag("while_playing");
        if (seconds is null == bar is null) throw new ToolArgumentException("give exactly one of seconds or bar");

        var state = _snapshot.Deck(deck);
        if (!state.IsLoaded) return Refuse($"deck {deck + 1} has no track loaded");
        var bars = new BarGrid(state.Sections.FirstDownbeatSec, state.Sections.BarPeriodSec);
        if (bar is not null && !bars.HasGrid) return Refuse($"deck {deck + 1} has no beat grid yet");
        var playing = state.IsPlaying;
        if (playing && !whilePlaying)
            return Refuse($"deck {deck + 1} is playing; pass while_playing: true to move the audible playhead");

        var asked = seconds ?? bars.SecondsAt(bar!.Value);
        // A file whose tags give no length still seeks: the app clamps to the audio it decoded.
        var end = state.DurationSeconds > 0 ? state.DurationSeconds : double.MaxValue;
        var target = Math.Clamp(asked, 0, end);

        _sender.Send(new SeekDeck(deck, target, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", deck)));

        var earliest = target - _options.SeekToleranceSeconds;
        var latest = target + _options.SeekToleranceSeconds + (playing ? _options.SeekWaitSeconds : 0);
        var at = string.Create(CultureInfo.InvariantCulture, $"{target:F1} s");
        return new ToolOutcome(
            () => state.Frame.PlaybackSeconds >= earliest && state.Frame.PlaybackSeconds <= latest,
            TimeSpan.FromSeconds(_options.SeekWaitSeconds),
            reached => reached
                ? _replies.Deck(deck, $"at {at}")
                : _replies.Error($"deck {deck + 1} did not reach {at}"));
    }

    private ToolOutcome Refuse(string message) => new(_replies.Error(message));
}
