using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Decks.MemoryCues;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;

namespace Sholto.App.Decks.Loops;

/// <summary>See <see cref="IManualLoopControl"/>. Keeps, per deck, the pending loop-in, the edge being adjusted
/// and the last loop that ran on this track (any source: manual, 4 BEAT, a pad, a saved loop), for RELOOP. A
/// loading deck forgets all three; a loop engaging clears the pending loop-in; the loop ending ends the adjust
/// mode.</summary>
public sealed class ManualLoopControl : IManualLoopControl
{
    // Two positions closer than this are the same position (well under one sample at 48 kHz).
    private const double SameSec = 1e-6;

    private readonly IDecks _decks;
    private readonly IBeatSnap _snap;
    private readonly ISavedLoopBeats _beats;
    private readonly IEventPublisher _publisher;
    private readonly ManualLoopOptions _options;
    private readonly ILog _log;
    private readonly double?[] _pendingIn = new double?[IDecks.Count];
    private readonly LoopEdge[] _adjusting = [LoopEdge.None, LoopEdge.None];
    private readonly LastLoop?[] _lastLoop = new LastLoop?[IDecks.Count];

    public ManualLoopControl(IDecks decks, IBeatSnap snap, ISavedLoopBeats beats, IEventPublisher publisher, IOptions<ManualLoopOptions> options, ILog log)
    {
        _decks = decks;
        _snap = snap;
        _beats = beats;
        _publisher = publisher;
        _options = options.Value;
        _log = log;
        _decks.Deck1.LoadStateChanged += s => OnLoadState(0, s);
        _decks.Deck2.LoadStateChanged += s => OnLoadState(1, s);
        _decks.Deck1.Looping.LoopChanged += r => OnLoopChanged(0, r);
        _decks.Deck2.Looping.LoopChanged += r => OnLoopChanged(1, r);
        Publish(0);
        Publish(1);
    }

    public void PressIn(int deck)
    {
        var session = _decks.DeckFor(deck);
        var (inSec, snapped) = SnapPlayhead(session);
        var looping = session.Looping;
        if (looping.ActiveLoopStartSec() is not null && looping.ActiveLoopEndSec() is { } end)
        {
            Resize(deck, session, inSec, end, snapped);
            return;
        }
        if (!session.IsLoaded) return;
        _pendingIn[deck] = inSec;
        Publish(deck);
    }

    public void PressOut(int deck)
    {
        var session = _decks.DeckFor(deck);
        var looping = session.Looping;
        var (outSec, snapped) = SnapPlayhead(session);
        if (looping.ActiveLoopStartSec() is { } start && looping.ActiveLoopEndSec() is not null)
        {
            Resize(deck, session, start, outSec, snapped);
            return;
        }
        if (_pendingIn[deck] is not { } inSec) return;

        // An OUT at or before the IN takes one beat from the IN.
        if (outSec - inSec < _options.MinLengthSec)
        {
            var grid = session.SectionGrid;
            if (grid.IsEmpty)
            {
                _log.Write(LogLevel.Info, $"deck {deck + 1}: loop out at or before loop in with no beatgrid — ignored");
                return;
            }
            outSec = inSec + grid.BeatPeriodSec;
            snapped = true;
        }

        looping.EngageLoop(inSec, outSec, snapped ? _beats.WholeBeats(session.SectionGrid, inSec, outSec) : null);
        // Engaged or refused (no stems), the pending loop-in is spent: nothing is left blinking.
        _pendingIn[deck] = null;
        Publish(deck);
        if (looping.ActiveLoop is null) return;
        JumpBackIfPast(session, inSec, outSec);
    }

    public void Reloop(int deck)
    {
        var session = _decks.DeckFor(deck);
        var looping = session.Looping;
        if (looping.ActiveLoopStartSec() is { } start)
        {
            session.Transport.SeekRelative(start - session.PlaybackSeconds);
            return;
        }
        if (_lastLoop[deck] is not { } last) return;
        looping.EngageLoop(last.StartSec, last.EndSec, last.Beats);
        if (looping.ActiveLoopStartSec() is { } engaged) session.Transport.SeekRelative(engaged - session.PlaybackSeconds);
    }

    public void ReloopOrExit(int deck)
    {
        var looping = _decks.DeckFor(deck).Looping;
        if (looping.ActiveLoop is null) Reloop(deck);
        else looping.ExitLoop();
    }

    public void ToggleAdjust(int deck, LoopEdge edge)
    {
        var looping = _decks.DeckFor(deck).Looping;
        var next = edge == LoopEdge.None || looping.ActiveLoop is null || _adjusting[deck] == edge ? LoopEdge.None : edge;
        if (next == _adjusting[deck]) return;
        _adjusting[deck] = next;
        Publish(deck);
    }

    public void MoveEdge(int deck, LoopEdge edge, double sec)
    {
        var session = _decks.DeckFor(deck);
        var looping = session.Looping;
        if (edge == LoopEdge.None || looping.ActiveLoopStartSec() is not { } start || looping.ActiveLoopEndSec() is not { } end) return;
        var snapped = _options.SnapToBeat && !session.SectionGrid.IsEmpty;
        var to = snapped ? _snap.Nearest(session.SectionGrid, sec) : sec;
        if (edge == LoopEdge.In) Resize(deck, session, to, end, snapped);
        else Resize(deck, session, start, to, snapped);
    }

    public bool TryAdjust(int deck, int jogDelta)
    {
        var edge = _adjusting[deck];
        if (edge == LoopEdge.None) return false;
        var session = _decks.DeckFor(deck);
        var looping = session.Looping;
        if (looping.ActiveLoopStartSec() is not { } start || looping.ActiveLoopEndSec() is not { } end)
        {
            _adjusting[deck] = LoopEdge.None;
            Publish(deck);
            return false;
        }
        var move = jogDelta * _options.AdjustSecsPerTick;
        if (edge == LoopEdge.In) Resize(deck, session, start + move, end, snapped: false);
        else Resize(deck, session, start, end + move, snapped: false);
        return true;
    }

    public bool IsAdjusting(int deck) => _adjusting[deck] != LoopEdge.None;

    /// <summary>Move the running loop to <paramref name="start"/>–<paramref name="end"/>, refused when that is shorter
    /// than <see cref="ManualLoopOptions.MinLengthSec"/> or starts before the track; then the jump-back rule.</summary>
    private void Resize(int deck, IDeckSession session, double start, double end, bool snapped)
    {
        if (end - start < _options.MinLengthSec - SameSec || start < 0)
        {
            _log.Write(LogLevel.Info, $"deck {deck + 1}: loop edge move to {start:0.000}–{end:0.000} s refused (shorter than {_options.MinLengthSec} s)");
            return;
        }
        var beats = snapped ? _beats.WholeBeats(session.SectionGrid, start, end) : null;
        session.Looping.ResizeLoop(start, end, beats);
        JumpBackIfPast(session, start, end);
    }

    /// <summary>A playhead already at or past the loop-out jumps back one loop length, so the loop wraps at once
    /// instead of playing on past it. Only on a deck the audio thread is not wrapping (stopped, or its wrap held off by a
    /// scratch): on a playing deck the audio thread carries the playhead back itself, at any moment, and a relative seek
    /// landing after that would jump back a second time, out of the loop.</summary>
    private void JumpBackIfPast(IDeckSession session, double start, double end)
    {
        if (session.Loading.IsPlaying && !session.IsScratching) return;
        if (session.PlaybackSeconds >= end - SameSec) session.Transport.SeekRelative(-(end - start));
    }

    /// <summary>The playhead, snapped to the nearest beat when snapping is on and the deck has a grid; and whether
    /// it was snapped.</summary>
    private (double Sec, bool Snapped) SnapPlayhead(IDeckSession session)
    {
        var playhead = session.PlaybackSeconds;
        var grid = session.SectionGrid;
        if (!_options.SnapToBeat || grid.IsEmpty) return (playhead, false);
        return (_snap.Nearest(grid, playhead), true);
    }

    private void OnLoopChanged(int deck, LoopRegion? region)
    {
        var looping = _decks.DeckFor(deck).Looping;
        if (region is not null)
        {
            if (looping.ActiveLoopStartSec() is { } start && looping.ActiveLoopEndSec() is { } end)
                _lastLoop[deck] = new LastLoop(start, end, looping.ActiveLoopBeats);
            if (_pendingIn[deck] is null) return;
            _pendingIn[deck] = null;   // a loop engaged from elsewhere spends the pending loop-in
            Publish(deck);
            return;
        }
        if (_adjusting[deck] == LoopEdge.None) return;
        _adjusting[deck] = LoopEdge.None;   // the loop ended: so does the adjust mode
        Publish(deck);
    }

    private void OnLoadState(int deck, DeckLoadState state)
    {
        if (state == DeckLoadState.Loaded) return;
        _lastLoop[deck] = null;
        if (_pendingIn[deck] is null && _adjusting[deck] == LoopEdge.None) return;
        _pendingIn[deck] = null;
        _adjusting[deck] = LoopEdge.None;
        Publish(deck);
    }

    private void Publish(int deck) => _publisher.Publish(new DeckLoopEditChanged(deck, _pendingIn[deck], _adjusting[deck]));
}
