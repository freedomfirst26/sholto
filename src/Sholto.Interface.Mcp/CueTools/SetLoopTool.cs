using System.Globalization;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;
using Sholto.Music;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Loops a number of beats, or changes the running loop to that length.</summary>
public sealed class SetLoopTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "set_loop";

    /// <summary>How far a running loop may be from the asked length and still be that length: loops follow the
    /// track's own beats, which wander a little around its BPM. The listed lengths are a factor of two apart.</summary>
    private const double SameLengthRatio = 0.02;

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "beats": {
              "type": "number",
              "enum": [0.25, 0.5, 1, 2, 4, 8, 16, 32],
              "description": "The loop's length in beats. A bar is 4 beats."
            }
          },
          "required": ["deck", "beats"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly double[] _lengths = [0.25, 0.5, 1, 2, 4, 8, 16, 32];

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Loop the deck for a number of beats, starting on the beat grid near the playhead. With a loop of another length " +
        "running, that loop is resized; with one of the same length running, nothing changes. Use exit_loop to stop looping.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var beats = BeatsFrom(arguments);

        if (!_snapshot.Deck(deck).IsLoaded) return new ToolOutcome(_replies.Error($"deck {deck + 1} has no track loaded"));
        // The Command is a toggle: sent for the length already running, it would exit the loop.
        if (IsLooping(_snapshot.Deck(deck), beats))
            return new ToolOutcome(_replies.Deck(deck, string.Create(CultureInfo.InvariantCulture, $"already looping {beats} beats")));

        _sender.Send(new ToggleBeatLoop(deck, 0, new Origin(InterfaceIds.Mcp, Name, "call", deck), beats));
        return new ToolOutcome(() => _snapshot.Deck(deck).Loop.Active
            ? _replies.Deck(deck, string.Create(CultureInfo.InvariantCulture, $"looping {beats} beats"))
            : _replies.Error("the app did not start a loop; the deck is not ready for loops yet (no beat grid, or its audio is still loading)"));
    }

    private double BeatsFrom(ToolArguments arguments)
    {
        double beats;
        try
        {
            beats = arguments.Number("beats", _lengths[0], _lengths[^1]);
        }
        catch (ToolArgumentException) when (arguments.Has("beats"))
        {
            throw NotListed();
        }
        return _lengths.Contains(beats) ? beats : throw NotListed();
    }

    private ToolArgumentException NotListed() =>
        new($"beats must be one of: {string.Join(", ", _lengths.Select(length => length.ToString(CultureInfo.InvariantCulture)))}");

    private bool IsLooping(DeckSnapshot state, double beats)
    {
        if (!state.Loop.Active || state.Tempo.SourceBpm <= 0) return false;
        var asked = new BeatRate(state.Tempo.SourceBpm).SecondsFor(beats);
        return Math.Abs(state.Loop.EndSec - state.Loop.StartSec - asked) <= asked * SameLengthRatio;
    }
}
