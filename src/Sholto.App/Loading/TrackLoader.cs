using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.Data.Analysis;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.App.Decks;

namespace Sholto.App.Loading;

/// <summary>See <see cref="ITrackLoader"/>. Decoding runs off the app thread; the decoded samples (or the
/// failure) are handed back to the deck on it.</summary>
public sealed class TrackLoader(
    ILibrarySession library,
    IDecks decks,
    IAudioFileDecoder decoder,
    IKeyAnalysisStore keyStore,
    IKeyAnalyzer keyAnalyzer,
    IAnalysisReporter reporter,
    IAppThread appThread,
    IEventPublisher publisher,
    ISearchPick pick,
    ILoadGuard guard,
    ILoadUndo undo,
    IStemSeparator stems,
    IBufferPool<float> samplePool,
    ILog log,
    ILog trackLog) : ITrackLoader
{
    private readonly ILibrarySession _library = library;
    private readonly IDecks _decks = decks;
    private readonly IAudioFileDecoder _decoder = decoder;
    // The composition root passes the switchable store, which is a no-op until the DB attaches.
    private readonly IKeyAnalysisStore _keyStore = keyStore;
    private readonly IKeyAnalyzer _keyAnalyzer = keyAnalyzer;
    private readonly IAnalysisReporter _reporter = reporter;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ISearchPick _pick = pick;
    private readonly ILoadGuard _guard = guard;
    private readonly ILoadUndo _undo = undo;
    private readonly IStemSeparator _stems = stems;
    // Decks decode into reused buffers, so a load does not allocate a track-sized array for the GC to collect (and pause the
    // playing deck's audio for).
    private readonly IBufferPool<float> _samplePool = samplePool;
    private readonly ILog _log = log;
    private readonly ILog _trackLog = trackLog;
    // Per deck, the id of its latest load. A decode that finishes after a newer load began is dropped. App thread.
    private readonly Dictionary<int, int> _generations = [];
    // Per library file, the cancel source of its latest re-analysis; a newer one cancels the older stem run. App thread.
    private readonly Dictionary<string, CancellationTokenSource> _reanalyses = [];

    // Decks whose track was re-analysed since it was loaded: they still show the old beats until it is loaded again. App thread.
    private readonly HashSet<int> _outdated = [];
    // The same, for the track still in the player while another loads over it: it holds again if that load fails.
    private readonly HashSet<int> _outdatedBehindLoad = [];

    public event Action<int, Track>? Accepted;

    /// <summary>The track LOAD and re-analyse mean: the search pick while search is active (null picks nothing),
    /// otherwise the highlighted library row. <paramref name="usePick"/> false always takes the library row.</summary>
    private Track? ResolveTrack(bool usePick = true) => usePick && _pick.Active ? _pick.PickedTrack : _library.SelectedTrack;

    /// <summary>Load the highlighted library track into a deck: show it at once, decode off the app thread,
    /// then hand the samples to the deck. A failed decode gives the deck back to the track it had. The controller never touches
    /// search, so its LOAD takes the library highlight even while search is open; other interfaces load the pick.</summary>
    public void Handle(in LoadSelectedIntoDeck command)
    {
        var track = ResolveTrack(usePick: command.Origin.InterfaceId != InterfaceIds.Controller);
        if (track is null) return;
        var deck = _decks.DeckFor(command.Deck);
        if (LeftAlone(deck, command.Deck, track) || !_guard.Permit(deck, track)) return;
        AcceptLoad(deck, command.Deck, track);
    }

    /// <summary>Load the library track with this file path into a deck, whatever is highlighted or picked. A path the
    /// library does not hold fails and loads nothing. The guard is skipped when the command says to replace a playing track, and a track that is
    /// already on is loaded again only when the command says so.</summary>
    public void Handle(in LoadTrackIntoDeck command)
    {
        if (_library.SummaryFor(command.FilePath)?.ToTrack() is not { } track)
        {
            _publisher.Publish(new TrackLoadFailed(command.Deck, command.FilePath, Path.GetFileName(command.FilePath)));
            return;
        }
        var deck = _decks.DeckFor(command.Deck);
        if ((!command.Reload && LeftAlone(deck, command.Deck, track)) || (!command.ReplacePlaying && !_guard.Permit(deck, track))) return;
        AcceptLoad(deck, command.Deck, track);
    }

    /// <summary>True, once announced, when the deck already holds this track or is loading it, so the load must do nothing.
    /// Asking for the track that is on means keep it, so a warning waiting to replace it goes.</summary>
    private bool LeftAlone(IDeckSession deck, int deckIndex, Track track)
    {
        if (deck.LoadedTrack?.FilePath != track.FilePath
            || deck.LoadState is not (DeckLoadState.Loading or DeckLoadState.Loaded)
            || NeedsRefresh(deck, deckIndex, track)) return false;
        _guard.Dismiss(deck);
        _publisher.Publish(new TrackAlreadyOnDeck(deckIndex, track.FilePath));
        return true;
    }

    /// <summary>Loading the track again is how a stopped deck picks up a re-analysis, or retries a beat analysis that failed.</summary>
    private bool NeedsRefresh(IDeckSession deck, int deckIndex, Track track) =>
        deck.LoadState == DeckLoadState.Loaded && !deck.IsPlaying
        && (_outdated.Contains(deckIndex)
            || (!deck.HasAnalysis && _reporter.ReportFor(track.FilePath).HasRequiredFailure));

    /// <summary>A load the guard let through: start it, make it the one undo reverts, and announce it.</summary>
    private void AcceptLoad(IDeckSession deck, int deckIndex, Track track)
    {
        var record = _undo.Capture(deck, track);
        StartLoad(deck, deckIndex, track, null);
        _undo.Commit(record);
        _publisher.Publish(new LoadAccepted(deckIndex, track.FilePath, track.Title, track.Artist));
        Accepted?.Invoke(deckIndex, track);
    }

    /// <summary>Undo the last accepted load, if it is still within its window: bump the deck's generation so an
    /// in-flight decode of the loaded track never lands, then empty the deck or load the previous track back
    /// (no guard, no <see cref="LoadAccepted"/>, no new undo record) at its previous position. The deck is left
    /// paused.</summary>
    public void Handle(in UndoLastLoad command)
    {
        if (_undo.Take() is not { } record) return;
        var deck = _decks.DeckFor(record.Deck);
        if (record.Previous is null)
        {
            _generations[record.Deck] = _generations.GetValueOrDefault(record.Deck) + 1;
            _outdated.Remove(record.Deck);
            _outdatedBehindLoad.Remove(record.Deck);
            deck.Unload();
        }
        else
        {
            StartLoad(deck, record.Deck, record.Previous, record.PreviousPosition);
        }
    }

    /// <summary>Show the track on the deck at once and decode it off the app thread, superseding any earlier load
    /// of the deck. When <paramref name="seekTo"/> is set the playhead goes there once the track lands.</summary>
    private int StartLoad(IDeckSession deck, int deckIndex, Track track, double? seekTo)
    {
        var mult = _library.GetBpmMultiplierFor(track.FilePath);
        var generation = _generations.GetValueOrDefault(deckIndex) + 1;
        _generations[deckIndex] = generation;
        if (_outdated.Remove(deckIndex)) _outdatedBehindLoad.Add(deckIndex);
        deck.BeginLoad(track, mult);
        _ = DecodeAndLoadAsync(deck, deckIndex, track, mult, generation, seekTo);
        return generation;
    }

    private async Task DecodeAndLoadAsync(
        IDeckSession deck, int deckIndex, Track track, double mult, int generation, double? seekTo)
    {
        AudioSamples audio;
        try
        {
            audio = await Task.Run(() => _decoder.DecodeInto(track.FilePath, _samplePool)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _trackLog.Error($"load into deck {deckIndex + 1} FAILED: {ex.Message}");
            _appThread.Post(() =>
            {
                if (IsSuperseded(deckIndex, generation)) return;
                FailLoad(deck, deckIndex, track);
            });
            return;
        }
        _appThread.Post(() =>
        {
            if (IsSuperseded(deckIndex, generation))
            {
                audio.Samples.Release();
                return;
            }
            try
            {
                deck.LoadTrack(track, track.FilePath, audio, mult);
                _outdatedBehindLoad.Remove(deckIndex);
                if (seekTo is { } fraction) deck.Transport.SeekToFraction(fraction);
            }
            catch (Exception ex)
            {
                _trackLog.Error($"load into deck {deckIndex + 1} FAILED: {ex.Message}");
                FailLoad(deck, deckIndex, track);
            }
        });
    }

    /// <summary>A newer load has begun on this deck, so this one's result must not touch it. App thread.</summary>
    private bool IsSuperseded(int deckIndex, int generation) => _generations[deckIndex] != generation;

    /// <summary>The load never happened, as far as the deck goes: it keeps the track it had, and there is nothing to undo. Say
    /// so, so an interface can tell the user. App thread.</summary>
    private void FailLoad(IDeckSession deck, int deckIndex, Track track)
    {
        deck.LoadFailed();
        _undo.Forget(deckIndex);
        if (_outdatedBehindLoad.Remove(deckIndex)) _outdated.Add(deckIndex);
        _publisher.Publish(new TrackLoadFailed(deckIndex, track.FilePath, track.Title));
    }

    /// <summary>Re-analyse the highlighted library track, or the search pick while search is active (browse knob held, or a library double-click).</summary>
    public void Handle(in ReanalyzeSelected command)
    {
        var track = ResolveTrack();
        if (track is null) return;
        var provider = _decks.Deck1.Loading.AnalysisProvider;
        if (provider is null)
        {
            _log.Warn($"{command.Origin.GestureName} re-analyze: no AnalysisProvider yet");
            return;
        }
        _log.Info($"{command.Origin.GestureName} → re-analyzing {track.FilePath}");
        // A newer re-analysis of the same file supersedes the older one's stem run.
        if (_reanalyses.Remove(track.FilePath, out var superseded)) superseded.Cancel();
        var cancel = new CancellationTokenSource();
        _reanalyses[track.FilePath] = cancel;
        _ = ReanalyzeAsync(track, provider, cancel);
    }

    /// <summary>Force-reanalyze a library track: recompute BPM/beats/peaks (BasicAnalysis) AND the Camelot
    /// key, overwriting the matching cache tiers, then update the library row in place and re-broadcast the
    /// harmony reference so the dimming refreshes. Then separate the stems (cached stems are reused, not
    /// recomputed), so the row ends up ticked as analysed.</summary>
    private async Task ReanalyzeAsync(
        Track track, Sholto.App.Analysis.Analyzers.IAnalysisProvider provider, CancellationTokenSource cancel)
    {
        try
        {
            var samples = await Task.Run(() => _decoder.Decode(track.FilePath)).ConfigureAwait(false);
            int rate = AudioFileDecoder.TargetSampleRate;

            var decodedTrack = new DecodedTrack(track.FilePath, samples, rate, AudioFileDecoder.TargetChannels);
            var basicTask = provider.RecomputeAsync(decodedTrack);
            var keyTask = _keyAnalyzer.AnalyzeAsync(decodedTrack, reporter: _reporter);

            var analysis = await basicTask.ConfigureAwait(false);
            var key = await keyTask.ConfigureAwait(false);
            try { await _keyStore.PutAsync(track.FilePath, key).ConfigureAwait(false); }
            catch (Exception ex) { _log.Error($"re-analyze key cache write failed: {ex.Message}"); }

            _appThread.Post(() =>
            {
                for (var i = 0; i < IDecks.Count; i++)
                    if (_decks.DeckFor(i).LoadedTrack?.FilePath == track.FilePath) _outdated.Add(i);
                _library.ApplyReanalysis(track.FilePath, analysis.Bpm, key.Key);
            });
            _log.Info($"re-analyzed {track.FilePath}: {analysis.Bpm:F1} BPM, key {key.Key?.ToCamelot()}");
            await SeparateStemsAsync(track.FilePath, cancel.Token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Surface it on the row as well as in the log — a re-analysis that throws here never touches
            // the reporter, so without this the row would silently keep whatever it had and the user
            // would never learn it didn't run.
            _log.Error($"re-analyze failed: {ex.Message}");
            var failure = $"{ex.GetType().Name}: {ex.Message}";
            _appThread.Post(() => _library.ReportReanalysisFailure(track.FilePath, failure));
        }
        finally
        {
            _appThread.Post(() =>
            {
                if (_reanalyses.TryGetValue(track.FilePath, out var current) && current == cancel) _reanalyses.Remove(track.FilePath);
                cancel.Dispose();
            });
        }
    }

    /// <summary>The stem half of a re-analysis. The separator waits its turn behind any deck's stem worker run, reuses
    /// cached stems, and reports progress, failure and cancellation on the row; a failure here leaves the BPM and key
    /// already applied. Skipped when stem worker is not installed, as on a deck load.</summary>
    private async Task SeparateStemsAsync(string filePath, CancellationToken ct)
    {
        if (!_stems.IsAvailable) return;
        try
        {
            await _stems.SeparateAsync(filePath, ct).ConfigureAwait(false);
            _appThread.Post(() => _library.ApplyStemsReady(filePath));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Superseded by a newer re-analysis: the separator has already reported the step cancelled.
        }
        catch (Exception ex)
        {
            // The separator has already put the failure on the row.
            _log.Error($"re-analyze stems failed: {ex.Message}");
        }
    }
}
