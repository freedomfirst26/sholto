using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Library;
using Sholto.Data.Logging;
using Sholto.Data.Timing;
using Sholto.App.Decks;

namespace Sholto.App.Performance;

/// <summary>See <see cref="IMagnetSnap"/>. Computed from jog recency, which is why it reads
/// <see cref="IJogRecencyReader"/>.</summary>
public sealed class MagnetSnap : IMagnetSnap
{
    private readonly IDecks _decks;
    private readonly IJogRecencyReader _recency;
    private readonly IBeatPairReader _pairs;
    private readonly IFrameClock _clock;
    private readonly MagnetismOptions _options;
    private readonly ILog _log;
    private readonly IBarPhaseError _barPhase;
    private readonly ITempoTouches _tempoTouches;
    private readonly IMagnetLock _lock;
    private readonly IMagnalockSwitch _magnalock;
    private const double MinSeekSec = 0.002;
    private const double SecondsPerMinute = 60.0;
    private MagnetLink _lastLink;
    private bool _quantizeFired;
    private bool _centreFired;
    private DateTime? _centreSince;
    // Set when Magnalock is switched on or a tempo is set on purpose (Yield): no automatic snap until the DJ jogs after this instant (or a lock is made).
    private DateTime? _jogNeededSince;
    // When each deck last started playing (MaxValue while stopped): the deck playing longer leads an automatic snap.
    private DateTime _playingSince1 = DateTime.MaxValue, _playingSince2 = DateTime.MaxValue;

    public MagnetSnap(IDecks decks, IJogRecencyReader recency, IBeatPairReader pairs, IFrameClock clock, IOptions<MagnetismOptions> options, ILog log, IBarPhaseError barPhase,
        ITempoTouches tempoTouches, IMagnetLock magnetLock, IMagnalockSwitch magnalock)
    {
        _decks = decks;
        _recency = recency;
        _pairs = pairs;
        _clock = clock;
        _options = options.Value;
        _log = log;
        _barPhase = barPhase;
        _tempoTouches = tempoTouches;
        _lock = magnetLock;
        _magnalock = magnalock;
        _magnalock.Changed += OnSwitched;
    }

    public event Action<MagnetLink>? LinkChanged;

    /// <summary>True while the magnet is holding the follower slaved to the leader.</summary>
    public bool IsLocked => _lock.IsLocked;

    /// <summary>
    /// Magnet-lock eligibility, the one gate every automatic act passes (link state, snaps, wheel resistance, glow).
    /// True iff Magnalock is switched on, both decks have completed basic analysis (BPM + beat grid), both
    /// are actually playing, neither is scratching, their shown BPMs (source x multiplier x tempo
    /// fader) are within <see cref="MagnetismOptions.BpmEligibilityTolerance"/> with the same half/double correction, and the user isn't rotating
    /// <em>both</em> jog wheels at once (a dual-jog gesture is deliberate; the magnet holds off).
    /// </summary>
    private bool IsBpmEligible()
    {
        if (!_magnalock.On) return false;
        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        if (!deck1.HasAnalysis || !deck2.HasAnalysis) return false;
        if (!deck1.Loading.IsPlaying || !deck2.Loading.IsPlaying) return false;
        // A scratching deck isn't a candidate for a magnetic beat-snap —
        // Quantize()'s SeekRelative would yank the platter out from under
        // the user's hand mid-gesture. (Also covers the force-Play() a
        // paused deck gets while scratched: without this gate that alone
        // could newly satisfy "both decks playing" and fire a surprise snap.)
        if (deck1.IsScratching || deck2.IsScratching) return false;
        // A looping deck's bar phase jumps at every wrap, so no new snap while one loops (a lock made before the loop
        // holds the tempo through it, MagnetLock): the desk log of 2026-12-20 shows ~25 snaps seeking a half-bar loop.
        if (deck1.Looping.ActiveLoop is not null || deck2.Looping.ActiveLoop is not null) return false;

        double eff1 = deck1.EffectiveBpm;
        double eff2 = deck2.EffectiveBpm;
        if (eff1 <= 0 || eff2 <= 0) return false;

        double diff = Math.Abs(eff1 - eff2) / Math.Max(eff1, eff2);
        if (diff > _options.BpmEligibilityTolerance) return false;
        if (!deck1.HasSameCorrection(deck2)) return false;

        // Both decks being jogged simultaneously → user is in the middle of
        // a manual adjustment, don't surprise them with a lock.
        if (_recency.BothDecksActivelyJogging) return false;

        return true;
    }

    public double Factor()
    {
        if (!IsBpmEligible()) return 0;
        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        var (p1, p2) = _pairs.Read(deck1, deck2);
        if (!p1.Valid || !p2.Valid) return 0;

        // The same bar-phase error the meter and the centre-zone snap use, wrapped to half a bar.
        double misalignBeats = Math.Abs(_barPhase.Beats(p1, p2));
        double t = Math.Min(misalignBeats / _options.PhaseWindowBeats, 1);
        return 1 - t * t * (3 - 2 * t);  // smoothstep, 1 at t=0 → 0 at t=1
    }

    public void Update()
    {
        TrackPlayStarts();
        // Publish the link state so the chain icon between the decks follows it.
        if (_lock.IsLocked && !_lock.Hold())
        {
            // Re-arm both snap paths (centre zone and jog release) so the usual conditions can lock again.
            _quantizeFired = false;
            _centreFired = false;
        }
        PublishLink();
        if (_recency.LastJogAt > _jogNeededSince) _jogNeededSince = null;

        double f = Factor();

        if (f < _options.DisengageThreshold)
            _quantizeFired = false;  // user pulled them apart; re-arm

        // Fire once: greens visible + user let go of the jog for a beat.
        // Crucial gate: ignore if the user hasn't jogged at all this session
        // (LastJogAt = DateTime.MinValue), or if their last jog was so long ago
        // that "the user just let go" isn't a believable framing any more. This
        // is what stops two decks running at different tempos from triggering a
        // surprise seek every time their phases drift into alignment.
        var sinceJog = _clock.Now - _recency.LastJogAt;
        bool userRecentlyReleasedJog =
            _recency.LastJogAt != DateTime.MinValue
            && sinceJog > _options.JogIdleForQuantize
            && sinceJog < _options.JogRecencyForQuantize;

        // Never while locked: the lock is already holding, and a re-snap would undo the offset it holds.
        if (!_lock.IsLocked
            && !_quantizeFired
            && _jogNeededSince is null
            && f >= _options.EngageThreshold
            && userRecentlyReleasedJog)
        {
            Quantize();
            _quantizeFired = true;
        }

        UpdateCentreZone();

        // Show greens whenever engaged AND we haven't snapped yet. Once snapped, the
        // visuals collapse — that's the "locked, hands off" signal.
        ShowGlow(f >= _options.EngageThreshold && !_quantizeFired);
    }

    /// <summary>Magnalock was switched. Off: let go of a held lock and clear the glow now, leaving both decks where they
    /// are and at the tempo they have. On: start afresh, and wait for a new jog.</summary>
    private void OnSwitched(bool on)
    {
        _quantizeFired = false;
        _centreFired = false;
        _centreSince = null;
        _jogNeededSince = on ? _clock.Now : null;
        if (!on)
        {
            _lock.Release("Magnalock switched off");
            ShowGlow(false);
        }
        PublishLink();
    }

    private void PublishLink()
    {
        var link = _lock.IsLocked ? MagnetLink.Locked : IsBpmEligible() ? MagnetLink.Eligible : MagnetLink.Off;
        if (link == _lastLink) return;
        _lastLink = link;
        LinkChanged?.Invoke(link);
    }

    private void ShowGlow(bool active)
    {
        _decks.Deck1.MagneticGlowSec = active ? _decks.Deck1.NearestDownbeatSec() : -1;
        _decks.Deck2.MagneticGlowSec = active ? _decks.Deck2.NearestDownbeatSec() : -1;
    }

    /// <summary>Centre-zone trigger: the bar-phase error (same value the phase meter shows) held within CentreSnapMs for CentreDwellMs snaps without a jog release.</summary>
    private void UpdateCentreZone()
    {
        var now = _clock.Now;
        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        _tempoTouches.Track(now);

        var (p1, p2) = _pairs.Read(deck1, deck2);
        double bpm = deck1.GridBpm > 0 ? deck1.GridBpm : deck2.GridBpm;
        bool measurable = p1.Valid && p2.Valid && bpm > 0 && IsBpmEligible();
        double errMs = measurable ? Math.Abs(_barPhase.Ms(p1, p2, bpm)) : double.PositiveInfinity;

        bool jogMoving = _recency.LastJogAt != DateTime.MinValue && now - _recency.LastJogAt <= _recency.ActiveJogWindow;
        bool touched = _recency.LastJogAt > _lock.LockedAt || _tempoTouches.LastAt > _lock.LockedAt;
        if (errMs > 2 * _options.CentreSnapMs || (touched && errMs > _options.CentreSnapMs)) _centreFired = false;

        bool inZone = errMs <= _options.CentreSnapMs && !jogMoving && _tempoTouches.LastAt != now && !_lock.IsLocked && !_centreFired && _jogNeededSince is null;
        if (!inZone)
        {
            _centreSince = null;
            return;
        }

        _centreSince ??= now;
        if ((now - _centreSince.Value).TotalMilliseconds < _options.CentreDwellMs) return;
        Quantize();
        _quantizeFired = true;
        _centreSince = null;
    }

    /// <summary>Notes the frame each deck started playing. A CUE preview, a hot-cue preview, PLAY: any start counts,
    /// so the deck that was already playing stays the older one and keeps the lead.</summary>
    private void TrackPlayStarts()
    {
        var now = _clock.Now;
        _playingSince1 = !_decks.Deck1.Loading.IsPlaying ? DateTime.MaxValue : _playingSince1 == DateTime.MaxValue ? now : _playingSince1;
        _playingSince2 = !_decks.Deck2.Loading.IsPlaying ? DateTime.MaxValue : _playingSince2 == DateTime.MaxValue ? now : _playingSince2;
    }

    /// <summary>Snap the deck that started playing later (on a tie: the last-jogged deck) to the other — phase aligns
    /// the downbeats AND tempo-locks so the link actually holds. Without the
    /// tempo lock, a fraction-of-a-percent BPM difference (e.g. 176.5 vs 176.6)
    /// would let the decks drift apart immediately after the snap.</summary>
    private void Quantize()
    {
        var deck1 = _decks.Deck1;
        var deck2 = _decks.Deck2;
        IDeckSession adjusted, reference;
        if (_playingSince1 != _playingSince2)
        {
            // The deck that was playing first leads; the one that came in later follows. Desk bug 2026-12-20: cue-play
            // taps on a 172 BPM deck 2 in time with a 174 BPM deck 1 snapped deck 1 (the last-jogged deck, or the one
            // further from its downbeat) onto deck 2, and the playing deck dropped to 172. Only BEAT SYNC, the DJ's
            // own choice, retunes a deck that was playing first.
            (adjusted, reference) = _playingSince1 < _playingSince2 ? (deck2, deck1) : (deck1, deck2);
        }
        else if (_recency.LastJoggedDeck == 1 || _recency.LastJoggedDeck == 2)
        {
            adjusted  = _recency.LastJoggedDeck == 1 ? deck1 : deck2;
            reference = _recency.LastJoggedDeck == 1 ? deck2 : deck1;
        }
        else
        {
            // No jog history — pick whichever deck is further from its own downbeat
            // (the one with more error to correct).
            double e1 = Math.Abs(deck1.PlaybackSeconds - deck1.NearestDownbeatSec());
            double e2 = Math.Abs(deck2.PlaybackSeconds - deck2.NearestDownbeatSec());
            (adjusted, reference) = e1 > e2 ? (deck1, deck2) : (deck2, deck1);
        }

        SnapTo(adjusted, reference);
    }

    public void Handle(in SyncDeck command) => SyncTo(command.Deck);

    public bool SyncTo(int deck)
    {
        if (deck != 0 && deck != 1) return false;
        var adjusted = _decks.DeckFor(deck);
        var reference = _decks.DeckFor(1 - deck);
        if (!adjusted.HasAnalysis || !reference.HasAnalysis) return false;
        if (adjusted.IsScratching || reference.IsScratching) return false;
        if (reference.EffectiveBpm <= 0 || adjusted.EffectiveBpm <= 0) return false;
        if (_lock.Joins(adjusted, reference))
        {
            // Already locked to this deck: a repeat press changes nothing.
            _quantizeFired = true;
            return true;
        }
        if (!SnapTo(adjusted, reference)) return true;  // other deck paused or corrected differently: tempo matched only
        // The deck is locked now: hide the green "about to snap" glow and don't let a later jog release re-fire.
        _quantizeFired = true;
        return true;
    }

    public void Yield(int deck)
    {
        if (deck != 0 && deck != 1) return;
        var chosen = _decks.DeckFor(deck);
        var other = _decks.DeckFor(1 - deck);
        if (_lock.Joins(other, chosen)) return;   // it leads: the follower takes its new tempo on the next frame
        _lock.Release("tempo set");
        _quantizeFired = false;
        _centreFired = false;
        _centreSince = null;
        // The decks may still be in time and nearly the same tempo: without this the centre zone would snap it straight back.
        if (chosen.Loading.IsPlaying && other.Loading.IsPlaying) _jogNeededSince = _clock.Now;
        PublishLink();
    }

    /// <summary>Tempo-match <paramref name="adjusted"/> to <paramref name="reference"/>, then seek it so its
    /// grid phase equals the reference's.</summary>
    private bool SnapTo(IDeckSession adjusted, IDeckSession reference)
    {
        // 1) Tempo-lock: pull the adjusted deck's EffectiveBpm onto the reference.
        adjusted.MatchEffectiveBpm(reference.EffectiveBpm);
        // A paused reference has no phase to match: tempo only, no seek, no lock.
        if (!reference.Loading.IsPlaying) return false;
        // Nor is there one to match when the grids count beats differently.
        if (!adjusted.HasSameCorrection(reference)) return false;

        // 2) Phase-snap by the bar-phase error (the meter's value), wrapped to the shortest way (half a bar),
        //    in the adjusted deck's own track seconds.
        double delta;
        var (pa, pr) = _pairs.Read(adjusted, reference);
        if (pa.Valid && pr.Valid)
        {
            delta = _barPhase.Beats(pa, pr) * SecondsPerMinute / adjusted.SourceBpm;
        }
        else
        {
            // No beat grid to read: fall back to the nearest-downbeat offsets.
            double refPhase = reference.PlaybackSeconds - reference.NearestDownbeatSec();
            double adjDownbeat = adjusted.NearestDownbeatSec();
            if (adjDownbeat < 0 || reference.NearestDownbeatSec() < 0) return false;
            double refRate = reference.Tempo.PlaybackSpeed;
            double adjRate = adjusted.Tempo.PlaybackSpeed;
            double wallPhase = refRate > 0 ? refPhase / refRate : refPhase;
            delta = (adjDownbeat + wallPhase * (adjRate > 0 ? adjRate : 1)) - adjusted.PlaybackSeconds;
        }
        bool seek = Math.Abs(delta) > MinSeekSec;
        if (seek) adjusted.Transport.SeekRelative(delta);
        _lock.Engage(adjusted, reference);
        _centreFired = true;
        _jogNeededSince = null;
        _tempoTouches.AcceptCurrent();   // our own tempo match is not a user tempo touch
        // One line per lock; "snap" only when it really moved the deck.
        _log.Info(seek
            ? $"snap: delta={delta:F4}s | refBpm={reference.EffectiveBpm:F3} adjBpm={adjusted.EffectiveBpm:F3}"
            : $"lock: in phase, no seek (delta={delta:F4}s) | refBpm={reference.EffectiveBpm:F3} adjBpm={adjusted.EffectiveBpm:F3}");
        return true;
    }
}
