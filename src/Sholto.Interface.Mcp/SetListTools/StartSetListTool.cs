using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary><c>start_set_list</c>: let Sholto follow a set list, then wait until it does or says why not.</summary>
public sealed class StartSetListTool(ICommandSender sender, IAppSnapshot snapshot, ISetPlayReplyWriter writer, IToolReplies replies,
    IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "set_id": { "type": "string", "description": "The set list's set_id." },
            "from_entry_id": { "type": "string", "description": "The entry_id of the song to start from. Leave out for the first song." }
          },
          "required": ["set_id"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly ISetPlayReplyWriter _writer = writer;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("start_set_list",
        "Follow a set list while the DJ plays it. With nothing playing, Sholto loads the first song, stopped; with a song of the set already "
        + "playing, the set picks up there. Nothing plays, loads or mixes by itself after that: the DJ loads each next song (the LOAD NEXT "
        + "button, or load_track with next_entry_id's song when the DJ asks you) and queues it (SHIFT + PLAY). A queued song then uses its "
        + "planned join's bars, length and stems. The DJ does the mix.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var setId = arguments.Id("set_id");
        var from = arguments.IdOrEmpty("from_entry_id");
        if (!_snapshot.Mix.PhraseTransitionsOn)
            return new ToolOutcome(_replies.Error(
                """phrase transitions are off: set "Features": { "PhraseTransitions": true } in ~/.config/sholto/settings.json and restart Sholto"""));

        var before = _snapshot.SetPlay;
        if (IsFollowing(before))
            return new ToolOutcome(before.SetListId == setId && from == Guid.Empty
                ? Started()
                : _replies.Error("Sholto already follows a set list; call stop_set_list first (it touches no deck)"));

        _sender.Send(new StartSetList(setId, from, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call")));
        return new ToolOutcome(() => IsAnswered(before, setId), TimeSpan.FromSeconds(_options.SetListWaitSeconds), _ => Finish(before, setId));
    }

    private ToolResult Finish(SetPlayChanged before, Guid setId)
    {
        var play = _snapshot.SetPlay;
        if (play.Stage != SetPlayStage.Off && IsAnswered(before, setId)) return Started();
        // The same refusal twice in a row looks like no change, so it is read here too.
        if (play.Stage == SetPlayStage.Off && play.Reason != SetPlayReason.None)
            return _replies.Error($"the set list did not start: {Words(play.Reason)}");
        return _replies.Error(string.Create(CultureInfo.InvariantCulture,
            $"the set list did not start within {_options.SetListWaitSeconds} s; read it with get_set_list and see the decks with get_state"));
    }

    private bool IsFollowing(SetPlayChanged play) => play.Stage is not (SetPlayStage.Off or SetPlayStage.Finished);

    // Finished, and Off with a reason, may be left from the run before: only a change is an answer then.
    private bool IsAnswered(SetPlayChanged before, Guid setId)
    {
        var play = _snapshot.SetPlay;
        if (IsFollowing(play)) return play.SetListId == setId;
        return play != before && (play.Stage == SetPlayStage.Finished ? play.SetListId == setId : play.Reason != SetPlayReason.None);
    }

    private ToolResult Started() => _replies.Body(json =>
    {
        var play = _snapshot.SetPlay;
        _writer.Write(json, play);
        if (!_snapshot.Deck(0).IsPlaying && !_snapshot.Deck(1).IsPlaying)
            json.WriteString("note", string.Create(CultureInfo.InvariantCulture, $"press PLAY on deck {(play.CurrentDeck == 1 ? 2 : 1)}"));
    });

    private string Words(SetPlayReason reason) => reason switch
    {
        SetPlayReason.Unplanned => "the next join is not planned",
        SetPlayReason.JoinPassed => "the playing song is already past its join",
        SetPlayReason.TookOver => "the DJ took over",
        SetPlayReason.TempoTooFar => "the tempos are too far apart",
        SetPlayReason.NeedsAnalysis => "a song has no analysis",
        SetPlayReason.NeedsCheck => "a join needs checking",
        SetPlayReason.SongMissing => "a song or its file is missing",
        SetPlayReason.DeckBusy => "the deck it needs is playing",
        SetPlayReason.LoadFailed => "a song could not be loaded",
        SetPlayReason.SetChanged => "the set list was changed or deleted",
        _ => "Sholto refused it",
    };
}
