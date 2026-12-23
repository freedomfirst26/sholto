using System.Globalization;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.SetListTools;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SongTools;

/// <summary>One analyze_songs call: read the songs, start the ones that need it, then read those again until one has begun.
/// The app ignores a request while another analysis runs and says nothing, so this is how a refusal shows. App thread only.</summary>
internal sealed class SongAnalysisStart(IReadOnlyList<Guid> ids, Origin origin, ICommandSender sender, IQueryAsker asker,
    IAppSnapshot snapshot, IToolReplies replies, double waitSeconds)
{
    /// <summary>Frame ticks between two looks at the songs.</summary>
    private const int TicksBetweenReads = 15;

    private const string Note = "ask get_song_details until state is ready";

    private readonly IReadOnlyList<Guid> _ids = ids;
    private readonly Origin _origin = origin;
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly double _waitSeconds = waitSeconds;

    private Task<IReadOnlyList<SongProfile>>? _read;
    private Guid[]? _started;
    private HashSet<Guid> _failedBefore = [];
    private ToolResult? _result;
    private int _ticks;

    /// <summary>One frame tick. True once the answer is known.</summary>
    public bool Advance()
    {
        if (_result is not null) return true;
        _read ??= Read(_ids);
        if (!_read.IsCompleted) return false;
        if (_started is null) Start();
        else if (HasBegun()) _result = Started(Note);
        else if (++_ticks >= TicksBetweenReads)
        {
            _ticks = 0;
            _read = Read(_started);
        }
        return _result is not null;
    }

    public ToolResult Finish(bool reached)
    {
        if (reached && _result is not null) return _result;
        return _replies.Error(_started is null
            ? string.Create(CultureInfo.InvariantCulture, $"no answer within {_waitSeconds} s; try again")
            : string.Create(CultureInfo.InvariantCulture,
                $"no song started within {_waitSeconds} s: only one analysis runs at a time and another may be running; try again when it is done"));
    }

    private void Start()
    {
        if (Songs() is not { } songs || songs.Count != _ids.Count)
        {
            _result = _replies.Error(SetListWords.NotReady);
            return;
        }
        for (var i = 0; i < songs.Count; i++)
        {
            if (Refusal(songs[i]) is not { } refusal) continue;
            _result = _replies.Error(string.Create(CultureInfo.InvariantCulture, $"track_ids[{i}] {refusal}"));
            return;
        }

        _started = [.. songs.Where(song => song.State is SongProfileState.NeedsAnalysis or SongProfileState.Failed).Select(song => song.TrackId)];
        _failedBefore = [.. songs.Where(song => song.State == SongProfileState.Failed).Select(song => song.TrackId)];
        if (_started.Length == 0)
        {
            _result = Started("every song is analysed already or being analysed now");
            return;
        }
        _sender.Send(new AnalyzeSongs(_started, _origin));
        // The app holds the analysis back while a deck plays, so there is no start to wait for.
        if (_snapshot.Deck(0).IsPlaying || _snapshot.Deck(1).IsPlaying)
            _result = Started("the analysis waits while a deck is playing, and is ignored when another one is running; " + Note);
        else _read = Read(_started);
    }

    private string? Refusal(SongProfile song) => song.State switch
    {
        SongProfileState.Unknown => "is not a song in the library",
        SongProfileState.FileMissing => $"(\"{song.Title}\") has no file: it was moved or its drive is not connected",
        _ => null,
    };

    // A song that failed before the request still reads Failed until its turn comes, so that proves nothing.
    private bool HasBegun() => Songs()?.Any(song => song.State is SongProfileState.Analyzing or SongProfileState.Ready
        || (song.State == SongProfileState.Failed && !_failedBefore.Contains(song.TrackId))) == true;

    private IReadOnlyList<SongProfile>? Songs() => _read is { IsCompletedSuccessfully: true } read ? read.Result : null;

    private Task<IReadOnlyList<SongProfile>> Read(IReadOnlyList<Guid> ids) =>
        _asker.AskAsync<GetSongProfiles, IReadOnlyList<SongProfile>>(new GetSongProfiles(ids));

    private ToolResult Started(string note) => _replies.Body(json =>
    {
        json.WriteNumber("started", _started!.Length);
        json.WriteString("note", note);
    });
}
