using Sholto.App.Audio.Recording;
using Microsoft.Extensions.Options;
using Sholto.App;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Controller;

namespace Sholto.Interface.Bench.Scratch;

/// <summary>
/// Winds deck 1's top platter through the real controller path (FLX4 jog events → gesture recognizer → TurnPlatter →
/// Platter → ScratchEngine → Deck → its in-memory provider) on a headless core, pulling the master through the real
/// output router one device buffer at a time, with jog messages, app frames and audio callbacks interleaved on one
/// timeline the way they are live. The deck plays a ramp (<see cref="PositionRamp"/>), so every output sample says
/// exactly which source frame the needle was on; the probe turns that into a per-millisecond velocity and measures
/// how steadily the audio followed a steady hand.
/// </summary>
/// <param name="hosts">Builds a fresh headless graph per wind.</param>
/// <param name="routers">Builds the output router the probe pulls the master through.</param>
/// <param name="deckFactory">Supplies the device format.</param>
/// <param name="ramp">Builds the probe track and decodes the output back to positions.</param>
/// <param name="scratch">The platter mapping (ticks per revolution, seconds per revolution).</param>
/// <param name="options">The probe's window and thresholds.</param>
public sealed class ScratchProbe(IHeadlessHostFactory hosts, ICueOutputRouterFactory routers, IBenchDeckFactory deckFactory,
    PositionRamp ramp, IOptions<ScratchOptions> scratch, IOptions<ScratchProbeOptions> options) : IScratchProbe
{
    private readonly IHeadlessHostFactory _hosts = hosts;
    private readonly ICueOutputRouterFactory _routers = routers;
    private readonly IBenchDeckFactory _deckFactory = deckFactory;
    private readonly PositionRamp _ramp = ramp;
    private readonly ScratchOptions _scratch = scratch.Value;
    private readonly ScratchProbeOptions _options = options.Value;

    // The FLX4 jog CC is centred on 64: one message carries at most 63 ticks either way.
    private const int MaxDeltaPerMessage = 63;

    // Fixed seed: a jittered run is the same every time.
    private const int JitterSeed = 20261220;

    public ScratchProbeResult Run(ScratchProbeCase wind, string? outWavPath = null)
    {
        var format = _deckFactory.DeckFormat;
        int rate = format.SampleRate;
        int channels = format.Channels;
        int trackFrames = (int)(_options.TrackSeconds * rate);
        var track = _ramp.Build(trackFrames);

        var render = _hosts.Create().OpenRender();
        using var session = render.Session;
        var deck = session.Deck1;
        deck.Load("scratch-probe", track, rate);
        if (wind.Stems)
        {
            var silent = new float[track.Length];
            var stems = new StemSamples(track, silent, silent, silent);
            deck.Loading.SwitchToStemMode(deck.Loading.BuildStemProvider(stems), stems);
        }
        deck.KeyLock = wind.KeyLock;
        deck.TempoPosition = wind.TempoPosition;
        deck.SeekToFraction(0.5);
        // Always play first: the lead's opening stretch at the deck's own speed calibrates the master path's gain.
        deck.Play();
        float playSpeed = deck.PlaybackSpeed;

        var router = _routers.Create(render.Engine, format, [session.Deck1, session.Deck2], masterCueActive: false, new NullMasterTap(), headphoneMix: null);
        var gestures = session.Gestures;
        var clock = gestures.Clock;
        var start = clock.Now;

        double leadMs = _options.LeadSeconds * 1000;
        double windEndMs = leadMs + wind.WindSeconds * 1000;
        double liftMs = windEndMs + wind.HoldSeconds * 1000;
        double endMs = liftMs + _options.TailSeconds * 1000;
        double bufferMs = wind.AudioBufferFrames * 1000.0 / rate;
        double ticksPerMs = wind.Rate * _scratch.PlatterTicksPerRevolution / (_scratch.VinylRevolutionSeconds * 1000);

        var hand = Script(wind, leadMs, windEndMs, liftMs, ticksPerMs);
        var output = new List<float>((int)(endMs / 1000 * rate) + wind.AudioBufferFrames);
        var buffer = new float[wind.AudioBufferFrames * channels];
        var jitter = new Random(JitterSeed);
        double nextAudio = 0, frameSlot = 0, nextFrame = 0;
        int nextHand = 0;
        double calibrationEndMs = _options.CalibrationSeconds * 1000;
        bool paused = false;

        while (nextAudio < endMs)
        {
            double handAt = nextHand < hand.Count ? hand[nextHand].AtMs : double.MaxValue;
            double now = Math.Min(nextAudio, Math.Min(nextFrame, handAt));
            var target = start + TimeSpan.FromTicks((long)Math.Round(now * TimeSpan.TicksPerMillisecond));
            if (target > clock.Now) clock.Advance(target - clock.Now);

            if (!paused && !wind.Playing && now >= calibrationEndMs)
            {
                deck.Pause();
                paused = true;
            }

            if (now == handAt)
            {
                gestures.Emit(hand[nextHand++].Event);
            }
            else if (now == nextFrame)
            {
                gestures.Pump();
                frameSlot += wind.FrameMs;
                nextFrame = Math.Max(now, frameSlot + (jitter.NextDouble() - 0.5) * wind.JitterMs);
            }
            else
            {
                Array.Clear(buffer);
                router.Process(buffer, channels);
                for (int f = 0; f < wind.AudioBufferFrames; f++) output.Add(buffer[f * channels]);
                nextAudio += bufferMs;
            }
        }

        if (outWavPath is not null)
        {
            using var writer = new WavWriter(outWavPath, rate, 1);
            writer.WriteInterleaved(output.ToArray());
        }

        int from = (int)((leadMs + _options.SettleMs) * rate / 1000);
        int to = (int)(windEndMs * rate / 1000);
        var raw = _ramp.Decode(output, trackFrames);
        // The master path scales the ramp (channel fader, crossfader, headroom); unity playback over the calibration
        // stretch moved playSpeed frames per frame, so that slope is the gain. Skip the first buffers (declick).
        int calFrom = wind.AudioBufferFrames * 2;
        int calTo = (int)(calibrationEndMs * rate / 1000);
        double gain = (raw[calTo - 1] - raw[calFrom]) / (calTo - 1 - calFrom) / playSpeed;
        var position = raw.Select(p => p / gain).ToArray();
        return Measure(wind, output, position, from, to, wind.HoldSeconds > 0 ? to : null);
    }

    /// <summary>The hand's whole script, in time order: touch at the start of the wind, a jog message every
    /// interval while the hand is on (ticks carried so the average speed is exact), lift and re-grip on the case's
    /// rhythm, lift at the end.</summary>
    private List<HandEvent> Script(ScratchProbeCase wind, double leadMs, double windEndMs, double liftMs, double ticksPerMs)
    {
        var jitter = new Random(JitterSeed + 1);
        var events = new List<HandEvent>();
        bool regrips = wind.RegripEveryMs > 0 && wind.RegripGapMs > 0;
        double strokeStart = leadMs;
        double carry = 0;
        while (strokeStart < windEndMs)
        {
            double strokeEnd = regrips ? Math.Min(strokeStart + wind.RegripEveryMs, windEndMs) : windEndMs;
            if (!wind.SideRing) events.Add(new HandEvent(strokeStart, new ControllerEvent.JogTouch(0, true)));
            if (!wind.SideRing && wind.FlickerEveryMs > 0 && wind.FlickerMs > 0)
            {
                for (double f = strokeStart + wind.FlickerEveryMs; f + wind.FlickerMs < strokeEnd; f += wind.FlickerEveryMs)
                {
                    events.Add(new HandEvent(f, new ControllerEvent.JogTouch(0, false)));
                    events.Add(new HandEvent(f + wind.FlickerMs, new ControllerEvent.JogTouch(0, true)));
                }
            }
            for (double t = strokeStart + wind.MessageIntervalMs; t < strokeEnd; t += wind.MessageIntervalMs)
            {
                carry += ticksPerMs * wind.MessageIntervalMs;
                int delta = Math.Clamp((int)Math.Truncate(carry), -MaxDeltaPerMessage, MaxDeltaPerMessage);
                carry -= delta;
                double late = wind.JitterMs > 0 ? jitter.NextDouble() * wind.JitterMs : 0;
                // The FLX4 reports a turn on the edge CC whenever the top is not being touched.
                var source = wind.SideRing || InFlicker(wind, strokeStart, t) ? JogSource.SideRing : JogSource.TopPlatter;
                if (delta != 0) events.Add(new HandEvent(Math.Min(t + late, strokeEnd - 1e-6), new ControllerEvent.JogRotated(0, delta, source)));
            }
            // The last stroke lifts after the hold (the hand rests on the stopped platter till then).
            double lift = strokeEnd >= windEndMs ? liftMs : strokeEnd;
            if (!wind.SideRing) events.Add(new HandEvent(lift, new ControllerEvent.JogTouch(0, false)));
            strokeStart = strokeEnd + (regrips ? wind.RegripGapMs : 0);
            if (!regrips) break;
        }
        // Late delivery bunches messages (their sum is unchanged); a stable sort keeps the touch edges in place.
        return events.OrderBy(e => e.AtMs).ToList();
    }

    private bool InFlicker(ScratchProbeCase wind, double strokeStart, double t)
    {
        if (wind.FlickerEveryMs <= 0 || wind.FlickerMs <= 0) return false;
        double into = (t - strokeStart) % wind.FlickerEveryMs;
        return t - strokeStart >= wind.FlickerEveryMs && into < wind.FlickerMs;
    }

    private ScratchProbeResult Measure(ScratchProbeCase wind, List<float> output, double[] position, int from, int to, int? stopFrom)
    {
        int block = _options.BlockFrames;
        var rates = new List<double>();
        double wrongWay = 0, stall = 0, silent = 0, maxStep = 0;
        double sign = Math.Sign(wind.Rate);
        double stallBelow = Math.Abs(wind.Rate) * _options.StallFraction;
        double blockMs = block * 1000.0 / _deckFactory.DeckFormat.SampleRate;
        for (int b = from; b + block <= to; b += block)
        {
            // A paused deck between strokes renders exact silence, which is not a position.
            if (output.Skip(b).Take(block).All(x => x == 0f))
            {
                silent += blockMs;
                continue;
            }
            double v = (position[b + block - 1] - position[b]) / (block - 1);
            rates.Add(v);
            if (v * sign < -stallBelow) wrongWay += blockMs;
            else if (v * sign < stallBelow) stall += blockMs;
        }
        for (int n = from + 1; n < to; n++)
            if (output[n] != 0f && output[n - 1] != 0f)
                maxStep = Math.Max(maxStep, Math.Abs(position[n] - position[n - 1]));

        double mean = rates.Count > 0 ? rates.Average() : 0;
        double variance = rates.Count > 0 ? rates.Sum(r => (r - mean) * (r - mean)) / rates.Count : 0;
        double jitter = Math.Abs(mean) > 1e-9 ? Math.Sqrt(variance) / Math.Abs(mean) : double.PositiveInfinity;
        double? stopMs = null;
        if (stopFrom is { } stopAt)
        {
            double stopBelow = Math.Abs(wind.Rate) * _options.StopFraction;
            for (int b = stopAt; b + block <= position.Length; b += block)
            {
                double v = (position[b + block - 1] - position[b]) / (block - 1);
                if (Math.Abs(v) < stopBelow)
                {
                    stopMs = (b - stopAt) * blockMs / block;
                    break;
                }
            }
        }
        return new ScratchProbeResult(wind, mean, jitter, wrongWay, stall, silent, maxStep, stopMs, rates);
    }
}
