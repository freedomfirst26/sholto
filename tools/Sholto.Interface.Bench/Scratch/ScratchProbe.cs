using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Analysis.Stems;
using Sholto.App.Library;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Rendering;

namespace Sholto.Interface.Bench.Scratch;

/// <summary>
/// Winds deck 1's top platter through the real controller path (FLX4 jog events → gesture recognizer → TurnPlatter →
/// Platter → ScratchEngine → Deck → its in-memory provider) on a headless core, pulling the master through the real
/// output router one device buffer at a time, with jog messages, app frames and audio callbacks interleaved on one
/// timeline the way they are live. The deck plays a ramp (<see cref="IPositionRamp"/>), so every output sample says
/// exactly which source frame the needle was on; the probe turns that into a per-millisecond velocity and measures
/// how steadily the audio followed a steady hand.
/// </summary>
/// <param name="hosts">Builds a fresh headless graph per wind.</param>
/// <param name="routers">Builds the output router the probe pulls the master through.</param>
/// <param name="deckFactory">Supplies the device format.</param>
/// <param name="ramp">Builds the probe track and decodes the output back to positions.</param>
/// <param name="handScripts">Scripts what the hand does to the platter.</param>
/// <param name="meter">Measures how steadily the output moved.</param>
/// <param name="scratch">The platter mapping (ticks per revolution, seconds per revolution).</param>
/// <param name="options">The probe's window and thresholds.</param>
public sealed class ScratchProbe(IHeadlessHostFactory hosts, ICueOutputRouterFactory routers, IBenchDeckFactory deckFactory,
    IPositionRamp ramp, IHandScriptFactory handScripts, IScratchMeter meter,
    IOptions<ScratchOptions> scratch, IOptions<ScratchProbeOptions> options) : IScratchProbe
{
    private readonly IHeadlessHostFactory _hosts = hosts;
    private readonly ICueOutputRouterFactory _routers = routers;
    private readonly IBenchDeckFactory _deckFactory = deckFactory;
    private readonly IPositionRamp _ramp = ramp;
    private readonly IHandScriptFactory _handScripts = handScripts;
    private readonly IScratchMeter _meter = meter;
    private readonly ScratchOptions _scratch = scratch.Value;
    private readonly ScratchProbeOptions _options = options.Value;

    private const string ProbeTrack = "scratch-probe";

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
        // Through the deck session, as a real load goes: the core works the platter only on a track it knows of.
        session.Core.Decks.Deck1.LoadTrack(new Track(ProbeTrack, ProbeTrack, "", TimeSpan.FromSeconds(_options.TrackSeconds)), ProbeTrack, track);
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

        var router = _routers.Create(render.Engine, format, [session.Deck1.EngineDeck(), session.Deck2.EngineDeck()], masterCueActive: false, new NullMasterTap(), headphoneMix: null);
        var gestures = session.Gestures;
        var clock = gestures.Clock;
        var start = clock.Now;

        double leadMs = _options.LeadSeconds * 1000;
        double windEndMs = leadMs + wind.WindSeconds * 1000;
        double liftMs = windEndMs + wind.HoldSeconds * 1000;
        double endMs = liftMs + _options.TailSeconds * 1000;
        double bufferMs = wind.AudioBufferFrames * 1000.0 / rate;
        double ticksPerMs = wind.Rate * _scratch.PlatterTicksPerRevolution / (_scratch.VinylRevolutionSeconds * 1000);

        var hand = _handScripts.Create(wind, leadMs, windEndMs, liftMs, ticksPerMs);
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
        return _meter.Measure(wind, output, position, rate, from, to, wind.HoldSeconds > 0 ? to : null);
    }
}
