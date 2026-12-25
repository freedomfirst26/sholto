using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Stems;
using Sholto.Data.Logging;
using Sholto.Music;

namespace Sholto.App.Audio.Decks;

/// <summary>
/// Beat loops, extracted out of <see cref="Deck"/>. v1 only supports the stem
/// path — the chunked / raw provider paths log and no-op until wrap support
/// lands there too (unchanged from the pre-extraction behaviour).
///
/// Loops are read on the audio thread (via the stem provider's own lock-free
/// state), but every member here runs on the UI/MIDI thread that mutates them —
/// nothing here is on the audio callback path, so the accessor-delegate
/// indirection below costs nothing that wasn't already being paid as a field
/// read on <c>Deck</c>.
///
/// Deck owns the data these methods read (the live stem provider, the current
/// analysis, playback position, sample count) because all of it is also read
/// by Deck's other components (playback, beatgrid). Rather than back-reference
/// Deck itself — which would let this class reach into arbitrary Deck state —
/// Deck hands in narrow accessor delegates for exactly what loop logic needs.
/// </summary>
internal sealed class DeckLooping(
    Func<StemMixDataProvider?> stemProvider,
    Func<TrackAnalysis> analysis,
    Func<long> positionFrames,
    Func<long> sampleCount,
    IOptions<LoopOptions> options,
    ILog log) : IDeckLooping
{
    /// <summary>Shortest allowed loop, in interleaved samples. Below this the
    /// wrap-crossfade tail has nowhere to fit.</summary>
    private const long MinLoopLengthSamples = 64;

    /// <summary>Slack on <see cref="LoopOptions.MinBeats"/>: a length worked out from whole samples lands a hair under
    /// the beats it stands for, and must still count as them.</summary>
    private const double MinBeatsSlack = 0.99;

    private readonly Func<StemMixDataProvider?> _stemProvider = stemProvider;
    private readonly Func<TrackAnalysis> _analysis = analysis;
    private readonly Func<long> _positionFrames = positionFrames;
    private readonly Func<long> _sampleCount = sampleCount;
    private readonly string _mode = options.Value.Mode;
    private readonly double _minBeats = options.Value.MinBeats;
    private readonly double _minLengthSec = options.Value.MinLengthSec;
    private readonly ILog _log = log;

    private LoopRegion? _activeLoop;
    private double? _activeLoopBeats;
    // A hand or a spinning platter has the playhead: no wrap reaches the provider until it lets go.
    private bool _wrapSuspended;
    // The running loop was set while the wrap was held off, so a playhead before it has not left it: it has yet to arrive.
    private bool _setWhileSuspended;

    /// <inheritdoc/>
    public LoopRegion? ActiveLoop => _activeLoop;

    /// <inheritdoc/>
    public double? ActiveLoopBeats => _activeLoopBeats;

    /// <inheritdoc/>
    public event Action<LoopRegion?>? LoopChanged;

    /// <summary>Engage an N-bar auto-loop snapped to the nearest downbeat. If
    /// a loop is already active this toggles it off (matches the FLX-4's 4
    /// BEAT button's "press again to exit" behaviour). No-op if the beatgrid
    /// hasn't landed yet.
    /// <para>The button is labelled "4 BEAT" on the controller but in practice
    /// — confirmed with the user's workflow — we treat the parameter as BARS,
    /// not beats. Default 4 = a 4-bar loop, which is the musically useful
    /// scale for DJing (it's a phrase, not just a beat).</para></summary>
    public void EnableBeatLoop(int bars)
    {
        if (_activeLoop is not null) { ExitLoop(); return; }
        var stemProvider = _stemProvider();
        if (stemProvider is null) { _log.Warn("loop: stems not loaded — ignored"); return; }
        var downbeats = _analysis().Basic?.DownbeatTimes;
        if (downbeats is null || downbeats.Length < 2)
        {
            _log.Warn("loop: downbeat grid not ready — ignored");
            return;
        }

        double bpm = _analysis().Basic?.Bpm ?? 0;
        if (bpm <= 0)
        {
            _log.Warn("loop: BPM unknown — ignored");
            return;
        }

        double nowSec = _positionFrames() / (double)AudioFileDecoder.TargetSampleRate;
        double secondsPerBar = new BeatRate(bpm).SecondsFor(CommonTime.BeatsPerBar);
        var beats = _analysis().Basic?.BeatTimes;

        // Loop-in / period strategy. Default is "beat-snap" — A/B testing
        // showed madmom's individual beat positions are reliable but its
        // downbeat (1-of-4) phase labeling drifts on some tracks (loop
        // landed on beat 2 or 4 instead of beat 1, audibly wrong rhythm).
        // Beat-snap sidesteps this by treating any beat as a valid loop-in
        // and deriving the period from N×4 consecutive beats — sample-exact
        // to madmom's beat grid, with no dependence on downbeat phase.
        //
        // LoopOptions.Mode values (SHOLTO_LOOP_MODE overrides at the composition root):
        //   beat-snap  (DEFAULT) loop-in = beat on the nearest downbeat; period = beatTimes[bidx+bars*4] − beatTimes[bidx]
        //                        Falls back to downbeat-grid if BeatTimes is empty.
        //   downbeat             loop-in = nearest downbeat; period = downbeats[idx+bars]
        //                        The old default — kept for A/B testing.
        //   bpm                  loop-in = nearest downbeat; period = bars × 60/bpm × 4
        //   no-snap / tap        loop-in = current play position; period = bars × 60/bpm × 4
                double inSec, outSec;
        string source;
        switch (_mode)
        {
            case "downbeat":
            {
                int inIdx = NearestBeatIndex(downbeats, nowSec);
                inSec = downbeats[inIdx];
                int outIdx = inIdx + bars;
                outSec = outIdx < downbeats.Length
                    ? downbeats[outIdx]
                    : inSec + bars * secondsPerBar;
                source = outIdx < downbeats.Length ? "downbeat-grid" : "downbeat-in/BPM-fallback";
                break;
            }
            case "bpm":
            {
                int inIdx = NearestBeatIndex(downbeats, nowSec);
                inSec = downbeats[inIdx];
                outSec = inSec + bars * secondsPerBar;
                source = "downbeat-in/BPM-period";
                break;
            }
            case "no-snap":
            case "tap":
            {
                inSec = nowSec;
                outSec = inSec + bars * secondsPerBar;
                source = "no-snap/BPM-period";
                break;
            }
            case "beat-snap":
            default:
            {
                if (beats is not null && beats.Length >= bars * CommonTime.BeatsPerBar + 1)
                {
                    // Loop-in is the beat that sits on the nearest downbeat (the big bar line). A
                    // downbeat ahead of the playhead needs no separate arming: the stem provider ignores
                    // loop bounds until the playhead is inside them, so the loop engages on arrival.
                    int dIdx = NearestBeatIndex(downbeats, nowSec);
                    int bIdx = NearestBeatIndex(beats, downbeats[dIdx]);
                    inSec = beats[bIdx];
                    int outBIdx = bIdx + bars * CommonTime.BeatsPerBar;
                    outSec = outBIdx < beats.Length
                        ? beats[outBIdx]
                        : inSec + bars * secondsPerBar;
                    source = outBIdx < beats.Length ? "beat-in/beatgrid" : "beat-in/BPM-fallback";
                }
                else
                {
                    // BeatTimes empty / short — usually means an old analysis
                    // record from before beat-level detection was wired in.
                    // Fall back to the downbeat grid so the loop still works.
                    int inIdx = NearestBeatIndex(downbeats, nowSec);
                    inSec = downbeats[inIdx];
                    int outIdx = inIdx + bars;
                    outSec = outIdx < downbeats.Length
                        ? downbeats[outIdx]
                        : inSec + bars * secondsPerBar;
                    source = outIdx < downbeats.Length ? "downbeat-grid-fallback" : "downbeat-in/BPM-fallback";
                }
                break;
            }
        }

        long inSample  = SecondsToInterleavedSample(inSec);
        long outSample = SecondsToInterleavedSample(outSec);

        long maxSample = _sampleCount() * 2;
        if (outSample > maxSample) outSample = maxSample;
        if (outSample - inSample < MinLoopLengthSamples) // sanity floor
        {
            _log.Warn("loop: computed range too small — ignored");
            return;
        }

        // Build the wrap-crossfade tail BEFORE publishing the loop region, so
        // the audio thread can't see a loop active without a tail to fade
        // with. (SetLoop publishes the region as one immutable snapshot, and
        // BuildLoopTail's Volatile.Write completes before that publish.)
        stemProvider.BuildLoopTail(outSample);

        var region = new LoopRegion(inSample, outSample);
        Start(stemProvider, region, bars * (double)CommonTime.BeatsPerBar);
        double actualLen = (outSample - inSample) / 2.0 / AudioFileDecoder.TargetSampleRate;
        double expectedLen = bars * secondsPerBar;
        _log.Info($"loop ON [{_mode}]: {bars} bars @ {bpm:F1} BPM, {inSec:F3}s → {outSec:F3}s, length {actualLen:F3}s (expected {expectedLen:F3}s, source: {source})");
        LoopChanged?.Invoke(region);
    }

    /// <summary>Halve the active loop's length (loop-in stays, loop-out moves).
    /// A halve that would go below <see cref="LoopOptions.MinBeats"/> is ignored: the loop runs on unchanged.
    /// No-op if not looping.</summary>
    public void HalveLoop()
    {
        var stemProvider = _stemProvider();
        if (_activeLoop is null || stemProvider is null) return;
        var r = _activeLoop.Value;
        long newLen = r.LengthSamples / 2;
        if (newLen < MinLoopLengthSamples || IsBelowHalvingFloor(newLen)) { _log.Info("loop: at minimum length"); return; }
        // Keep loop-out frame-aligned (stereo, so even).
        newLen &= ~1L;
        var next = new LoopRegion(r.StartSample, r.StartSample + newLen);
        _activeLoopBeats /= 2;
        stemProvider.BuildLoopTail(next.EndSample);
        Publish(stemProvider, next);
        _log.Info($"loop ½×: now {next.LengthSamples} samples");
        LoopChanged?.Invoke(next);
    }

    /// <summary>Whether the running loop halved to <paramref name="newLen"/> samples is too short: in beats when its
    /// length in beats is known or the track's tempo gives it, else in seconds.</summary>
    private bool IsBelowHalvingFloor(long newLen)
    {
        double newSec = newLen / 2.0 / AudioFileDecoder.TargetSampleRate;
        double bpm = _analysis().Basic?.Bpm ?? 0;
        double? newBeats = _activeLoopBeats / 2 ?? (bpm > 0 ? new BeatRate(bpm).BeatsIn(newSec) : null);
        return newBeats is { } beats ? beats < _minBeats * MinBeatsSlack : newSec < _minLengthSec;
    }

    /// <summary>Double the active loop's length, clamped to track end. No-op if
    /// not looping.</summary>
    public void DoubleLoop()
    {
        var stemProvider = _stemProvider();
        if (_activeLoop is null || stemProvider is null) return;
        var r = _activeLoop.Value;
        long newLen = r.LengthSamples * 2;
        long maxSample = _sampleCount() * 2;
        long newOut = r.StartSample + newLen;
        bool clamped = newOut > maxSample;
        if (clamped) newOut = maxSample;
        if (newOut <= r.StartSample) return;
        var next = new LoopRegion(r.StartSample, newOut & ~1L);
        // Cut short by the track's end, the loop is no longer a whole number of the grid's beats.
        _activeLoopBeats = clamped ? null : _activeLoopBeats * 2;
        stemProvider.BuildLoopTail(next.EndSample);
        Publish(stemProvider, next);
        _log.Info($"loop 2×: now {next.LengthSamples} samples");
        LoopChanged?.Invoke(next);
    }

    /// <summary>Exit the active loop; playback continues forward from the
    /// current cursor (no snap-back to loop-in). No-op if not looping.
    /// Also used by <c>Deck.ResetControls</c> to clear any active loop on a
    /// fresh track — same semantics, so it just calls this.</summary>
    public void ExitLoop()
    {
        if (_activeLoop is null) return;
        _activeLoop = null;
        _activeLoopBeats = null;
        _setWhileSuspended = false;
        _stemProvider()?.SetLoop(null);
        _log.Info("loop OFF");
        LoopChanged?.Invoke(null);
    }

    /// <inheritdoc/>
    public void EngageLoop(double startSec, double endSec, double? lengthBeats)
    {
        var stemProvider = _stemProvider();
        if (stemProvider is null) { _log.Warn("loop: stems not loaded — ignored"); return; }
        if (TryRegion(startSec, endSec, "engage") is not { } region) return;

        // Tail before region, as EnableBeatLoop: the audio thread never sees a loop without its tail.
        stemProvider.BuildLoopTail(region.EndSample);
        Start(stemProvider, region, lengthBeats);
        _log.Info($"loop ON [manual]: {startSec:F3}s → {region.EndSample / 2.0 / AudioFileDecoder.TargetSampleRate:F3}s" +
                  (lengthBeats is { } beats ? $", {beats:0.###} beats" : ""));
        LoopChanged?.Invoke(region);
    }

    /// <inheritdoc/>
    public void ResizeLoop(double startSec, double endSec, double? lengthBeats)
    {
        var stemProvider = _stemProvider();
        if (_activeLoop is null || stemProvider is null) return;
        if (TryRegion(startSec, endSec, "resize") is not { } region) return;

        stemProvider.BuildLoopTail(region.EndSample);
        _activeLoopBeats = lengthBeats;
        Publish(stemProvider, region);
        _log.Info($"loop resized: now {region.LengthSamples} samples");
        LoopChanged?.Invoke(region);
    }

    /// <summary>A new loop starts running.</summary>
    private void Start(StemMixDataProvider stemProvider, LoopRegion region, double? lengthBeats)
    {
        _activeLoopBeats = lengthBeats;
        _setWhileSuspended = _wrapSuspended;
        Publish(stemProvider, region);
    }

    /// <summary>The one place a running loop's region is kept and handed to the audio (its tail is built already). While a scratch
    /// holds the wrap off the audio gets nothing: the release puts the region in.</summary>
    private void Publish(StemMixDataProvider stemProvider, LoopRegion region)
    {
        _activeLoop = region;
        if (!_wrapSuspended) stemProvider.SetLoop(region);
    }

    /// <summary>The loop region for track seconds <paramref name="startSec"/>–<paramref name="endSec"/>, the end
    /// clamped to the track's end; null (and a warning) for a negative start or a loop under the shortest length.</summary>
    private LoopRegion? TryRegion(double startSec, double endSec, string what)
    {
        if (!double.IsFinite(startSec) || !double.IsFinite(endSec) || startSec < 0)
        {
            _log.Warn($"loop {what}: {startSec:F3}s → {endSec:F3}s is not inside the track — ignored");
            return null;
        }
        long inSample = SecondsToInterleavedSample(startSec);
        long outSample = SecondsToInterleavedSample(endSec);
        long maxSample = _sampleCount() * 2;
        if (outSample > maxSample) outSample = maxSample;
        if (outSample - inSample < MinLoopLengthSamples)
        {
            _log.Warn($"loop {what}: range too small — ignored");
            return null;
        }
        return new LoopRegion(inSample, outSample);
    }

    /// <summary>A platter scratch or backspin overrides the loop wrap while it lasts: <paramref name="suspended"/>
    /// true stops the provider wrapping (the loop stays active and shown). On release (false) the wrap returns if the
    /// playhead is still inside the loop; if the scratch left it, the loop is exited rather than yanking playback back. A
    /// loop set during the scratch that starts ahead of the playhead is kept: playback runs into it.</summary>
    public void SetWrapSuspended(bool suspended)
    {
        if (_wrapSuspended == suspended) return;
        _wrapSuspended = suspended;
        if (_activeLoop is not { } region) return;
        if (suspended)
        {
            _stemProvider()?.SetLoop(null);
            return;
        }
        bool yetToArrive = _setWhileSuspended;
        _setWhileSuspended = false;
        long pos = _positionFrames() * 2; // loop bounds are interleaved samples
        if (pos < region.EndSample && (pos >= region.StartSample || yetToArrive)) _stemProvider()?.SetLoop(region);
        else ExitLoop();
    }

    /// <summary>Shift an active loop by <paramref name="seconds"/> so it tracks
    /// a beatgrid phase nudge. Out-of-bounds shifts are dropped (loop stays
    /// put). Not on <see cref="IDeckLooping"/> — called only by
    /// <see cref="DeckBeatgrid"/>, a sibling component, via a delegate Deck
    /// wires at construction (see Deck's constructor).</summary>
    internal void ShiftLoop(double seconds)
    {
        var stemProvider = _stemProvider();
        if (_activeLoop is null || stemProvider is null) return;
        var current = _activeLoop.Value;
        long shiftSamples = ((long)Math.Round(seconds * AudioFileDecoder.TargetSampleRate) * 2) & ~1L;
        long newIn  = current.StartSample + shiftSamples;
        long newOut = current.EndSample   + shiftSamples;
        long maxSample = _sampleCount() * 2;
        if (newIn < 0 || newOut > maxSample) return;
        stemProvider.BuildLoopTail(newOut);
        var nextRegion = new LoopRegion(newIn, newOut);
        Publish(stemProvider, nextRegion);
        LoopChanged?.Invoke(nextRegion);
    }

    private long SecondsToInterleavedSample(double sec)
    {
        long s = (long)Math.Round(sec * AudioFileDecoder.TargetSampleRate) * 2;
        return s & ~1L;
    }

    private int NearestBeatIndex(double[] beatTimes, double pos)
    {
        // Linear scan is fine — beat counts are O(few hundred). Binary search
        // would shave microseconds nobody will feel.
        int best = 0;
        double bestDelta = Math.Abs(beatTimes[0] - pos);
        for (int i = 1; i < beatTimes.Length; i++)
        {
            double d = Math.Abs(beatTimes[i] - pos);
            if (d < bestDelta) { best = i; bestDelta = d; }
        }
        return best;
    }
}
