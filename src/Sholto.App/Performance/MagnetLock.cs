using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Data.Logging;
using Sholto.Data.Timing;
using Sholto.Music;

namespace Sholto.App.Performance;

public sealed class MagnetLock(IDecks decks, IJogRecencyReader recency, IBeatPairReader pairs, IFrameClock clock,
    IOptions<MagnetismOptions> options, ILog log, IBarPhaseError barPhase, ITempoTouches tempoTouches) : IMagnetLock
{
    private const double MidiSteps = 127;
    private const double SecondsPerMinute = 60.0;
    private const double MsPerSecond = 1000.0;
    private const double MsPerMinute = SecondsPerMinute * MsPerSecond;

    private readonly IDecks _decks = decks;
    private readonly IJogRecencyReader _recency = recency;
    private readonly IBeatPairReader _pairs = pairs;
    private readonly IFrameClock _clock = clock;
    private readonly MagnetismOptions _options = options.Value;
    private readonly ILog _log = log;
    private readonly IBarPhaseError _barPhase = barPhase;
    private readonly ITempoTouches _tempoTouches = tempoTouches;
    private IDeckSession? _follower, _leader;
    private DateTime _holdAt, _settleUntil;
    private double _followerPos, _leaderPos, _faderAtLock = double.NaN, _nudge;
    // Jogs after this instant take the lock away; a jog inside a loop moves it forward instead (it sets the offset).
    private DateTime _jogBaseline;
    // The bar-phase error, in beats, the lock holds: 0 after a snap, the user's nudge after a loop.
    private double _offsetBeats;
    private bool _looping, _reanchor;

    public bool IsLocked { get; private set; }

    public DateTime LockedAt { get; private set; }

    public bool Joins(IDeckSession follower, IDeckSession leader) =>
        IsLocked && ReferenceEquals(_follower, follower) && ReferenceEquals(_leader, leader);

    public void Engage(IDeckSession follower, IDeckSession leader)
    {
        IsLocked = true;
        LockedAt = _clock.Now;
        _jogBaseline = LockedAt;
        _offsetBeats = 0;
        _looping = false;
        _reanchor = false;
        _follower = follower;
        _leader = leader;
        _settleUntil = LockedAt + _options.LockSettle;
        HoldPositions(follower, leader, LockedAt);
        _faderAtLock = follower.PhysicalTempoPosition;
        _nudge = 0;
    }

    public bool Hold()
    {
        if (LockBreak() is not { } why) return true;
        Release(why);
        return false;
    }

    public void Release(string why)
    {
        if (!IsLocked) return;
        IsLocked = false;
        _log.Info($"unlock: {why}");
    }

    /// <summary>Holds the lock for one tick: returns why it broke (the user took the follower back, either deck stopped
    /// playing normally, the phase ran away) or null while it holds, slaving the follower's tempo to the leader's and
    /// nudging its rate so the bar phase stays at the held offset (0 after a snap). A seek on the leader alone is
    /// followed by a re-align; a seek on the follower alone unlocks. While either deck loops the bar phase jumps at every
    /// wrap, so only the tempo is held, and a jog there is the user moving the offset: when the loop ends, the phase it
    /// left becomes the offset held. Allocation-free.</summary>
    private string? LockBreak()
    {
        var follower = _follower;
        var leader = _leader;
        if (follower is null || leader is null) return "no decks";
        if (!follower.HasAnalysis || !leader.HasAnalysis) return "analysis gone";
        if (follower.IsScratching || leader.IsScratching) return "scratch";
        if (!follower.Loading.IsPlaying || !leader.Loading.IsPlaying) return "a deck stopped";
        if (FaderMoved(follower)) return "tempo fader moved";

        double leaderBpm = leader.GridBpm;
        if (leaderBpm <= 0 || follower.SourceBpm <= 0) return "no tempo";

        var now = _clock.Now;
        if (follower.Looping.ActiveLoop is not null || leader.Looping.ActiveLoop is not null)
        {
            // Inside a loop: hold the tempo only, and take any jog as the user setting the offset.
            _looping = true;
            _jogBaseline = now;
            _nudge = 0;
            HoldPositions(follower, leader, now);
            return FollowTempo(follower, leaderBpm);
        }
        if (_looping)
        {
            // Out of the loop: once the play position settles, the phase the user left is the offset to hold.
            _looping = false;
            _reanchor = true;
            _settleUntil = now + _options.LockSettle;
        }
        if (JogAt(follower) > _jogBaseline || JogAt(leader) > _jogBaseline) return "jog";

        double dt = Math.Max((now - _holdAt).TotalSeconds, 0);
        double followerPos = follower.PlaybackSeconds;
        double leaderPos = leader.PlaybackSeconds;
        bool settling = now < _settleUntil;
        bool leaderJumped = false;
        if (!settling && dt > 0)
        {
            if (Jumped(followerPos - _followerPos, dt * follower.Tempo.PlaybackSpeed)) return "follower seeked";
            leaderJumped = Jumped(leaderPos - _leaderPos, dt * leader.Tempo.PlaybackSpeed);
        }
        HoldPositions(follower, leader, now);

        var (pf, pl) = _pairs.Read(follower, leader);
        double target = leaderBpm;
        if (pf.Valid && pl.Valid)
        {
            if (leaderJumped)
            {
                // The leader beat-jumped: carry the follower to the leader's bar phase (plus the held offset) and keep the lock.
                follower.Transport.SeekRelative(new BeatRate(follower.SourceBpm).SecondsFor(_barPhase.BeatsFromHeld(pf, pl, _offsetBeats)));
                _settleUntil = now + _options.LockSettle;
                _nudge = 0;
            }
            else if (!settling)
            {
                if (_reanchor)
                {
                    _reanchor = false;
                    _offsetBeats = _barPhase.Beats(pf, pl);
                    _log.Info($"hold: offset {_offsetBeats * MsPerMinute / leaderBpm:F1} ms after the loop");
                }
                double errMs = _barPhase.BeatsFromHeld(pf, pl, _offsetBeats) * MsPerMinute / leaderBpm;
                if (Math.Abs(errMs) > _options.HoldBreakMs) return "phase ran away";
                double want = Math.Clamp(errMs * _options.HoldGainPerMs, -_options.HoldNudgeCap, _options.HoldNudgeCap);
                _nudge += (want - _nudge) * (1 - Math.Exp(-dt / _options.HoldSmoothSec));
                target = leaderBpm * (1 + _nudge);
            }
        }
        return FollowTempo(follower, target);
    }

    private void HoldPositions(IDeckSession follower, IDeckSession leader, DateTime now)
    {
        _holdAt = now;
        _followerPos = follower.PlaybackSeconds;
        _leaderPos = leader.PlaybackSeconds;
    }

    /// <summary>Sets the tempo of the follower's grid to <paramref name="target"/>; "out of range" when its fader cannot reach
    /// the leader. Grid tempos, so a half/double correction made during the lock moves nothing.</summary>
    private string? FollowTempo(IDeckSession follower, double target)
    {
        follower.MatchEffectiveBpm(target * follower.BpmMultiplier);
        // Our own tempo writes are not user tempo touches.
        _tempoTouches.AcceptCurrent();

        double leaderBpm = _leader!.GridBpm;
        double followerBpm = follower.GridBpm;
        return Math.Abs(followerBpm - leaderBpm) / Math.Max(leaderBpm, followerBpm) > 2 * _options.HoldNudgeCap + _options.TempoMatchTolerance
            ? "tempo out of range"
            : null;
    }

    private DateTime JogAt(IDeckSession deck) => ReferenceEquals(deck, _decks.Deck1) ? _recency.LastJogAt1 : _recency.LastJogAt2;

    private bool Jumped(double movedSec, double expectedSec) => Math.Abs(movedSec - expectedSec) * MsPerSecond > _options.SeekDetectMs;

    /// <summary>The follower's physical tempo fader moved by more than the soft-takeover dead zone since the lock.</summary>
    private bool FaderMoved(IDeckSession follower)
    {
        double now = follower.PhysicalTempoPosition;
        if (double.IsNaN(now)) return false;
        // The first reading after a lock is the baseline, not a move.
        if (double.IsNaN(_faderAtLock))
        {
            _faderAtLock = now;
            return false;
        }
        // Whole MIDI steps: a one-step wobble is noise; two or more is the user.
        double steps = Math.Abs(Math.Round(now * MidiSteps) - Math.Round(_faderAtLock * MidiSteps));
        return steps > Math.Round(_options.TempoUnlockDeadZone * MidiSteps);
    }
}
