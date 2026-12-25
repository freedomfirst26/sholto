using System.Text.Json.Nodes;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Tempo;
using Sholto.Data.Effects;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>The ten deck effects, each built as <see cref="DeckEffectFactory"/> builds it with default options, and the
/// scripts each is driven with.</summary>
internal sealed class EffectVectorsFactory(VectorSignals signals, RouterFixtureFactory formats)
{
    // A fast tempo, so beat-long delays and cycles fit in a short case: a beat is 6000 frames.
    private const double Bpm = 480;
    private const int Mix = 100;

    private readonly VectorSignals _signals = signals;
    private readonly RouterFixtureFactory _formats = formats;
    private readonly TempoMath _tempo = new();
    private readonly PadEffectOptions _pad = new();
    private readonly TrimOptions _trim = new();
    private readonly float _drive = (float)new EffectDriveOptions().InputReference;

    public IReadOnlyList<IVectorUnit> Create() =>
    [
        Unit("fx-trim", f => new TrimEffect(f, new EffectOutputStage(f), _trim),
            n => new JsonObject { ["trimMaxDb"] = n.Of(_trim.MaxDb) }, Trim()),
        Unit("fx-eq", f => new BiquadEq3Band(f, new EffectOutputStage(f)), _ => new JsonObject(), Eq()),
        Unit("fx-color-filter", f => new DjFilter(f, new EffectOutputStage(f), _drive), Drive, ColorFilter()),
        Unit("fx-echo", f => new EchoEffect(f, _tempo, new EffectOutputStage(f)), _ => new JsonObject(), BeatSynced(0.125, 0.5, 4)),
        Unit("fx-roll", f => new BeatRepeatEffect(f, _tempo, new EffectOutputStage(f)), _ => new JsonObject(), BeatSynced(0.0625, 0.25, 4)),
        Unit("fx-crush", f => new CrushEffect(f, new EffectOutputStage(f), _drive), Drive, Crush()),
        Unit("fx-trans", f => new TransEffect(f, new EffectOutputStage(f)), _ => new JsonObject(), Trans()),
        Unit("fx-reverb", f => new ReverbEffect(f, _tempo, new EffectOutputStage(f), _pad), Pad, BeatSynced(1, 4, 16)),
        Unit("fx-flanger", f => new FlangerEffect(f, new EffectOutputStage(f), _pad), Pad, BeatSynced(1, 2, 32)),
        Unit("fx-sweep", f => new FilterSweepEffect(f, new EffectOutputStage(f), _pad), Pad, BeatSynced(1, 2, 32)),
    ];

    private IVectorUnit Unit(string name, Func<AudioFormat, DeckEffect> build, Func<VectorNumbers, JsonObject> options,
        IReadOnlyList<EffectVectorCase> cases) =>
        new EffectVectors(name, build, options, cases, _signals, _formats);

    private JsonObject Drive(VectorNumbers n) => new() { ["inputReference"] = n.Of(_drive) };

    private JsonObject Pad(VectorNumbers n) => new()
    {
        ["pad"] = new JsonObject
        {
            ["reverbMinSeconds"] = n.Of(_pad.ReverbMinSeconds),
            ["reverbMaxSeconds"] = n.Of(_pad.ReverbMaxSeconds),
            ["reverbDamping"] = n.Of(_pad.ReverbDamping),
            ["reverbWetGain"] = n.Of(_pad.ReverbWetGain),
            ["reverbInputGain"] = n.Of(_pad.ReverbInputGain),
            ["flangerMinDelayMs"] = n.Of(_pad.FlangerMinDelayMs),
            ["flangerMaxDelayMs"] = n.Of(_pad.FlangerMaxDelayMs),
            ["flangerFeedback"] = n.Of(_pad.FlangerFeedback),
            ["filterResonance"] = n.Of(_pad.FilterResonance),
            ["filterMinHz"] = n.Of(_pad.FilterMinHz),
            ["filterMaxHz"] = n.Of(_pad.FilterMaxHz),
        },
    };

    // Echo, roll, reverb, flanger and filter sweep share Enabled (0), Beats (1) and Mix.
    private IReadOnlyList<EffectVectorCase> BeatSynced(double shortest, double usual, double longest) =>
    [
        new("on-off-mid-stream", run =>
        {
            run.Tempo(Bpm);
            run.Set(1, usual);
            run.Process(512);
            run.Set(0, 1);
            run.Process(512, 333, 1, 4096, 960);
            run.Set(0, 0);
            run.Process(100, 1500, 4096);
            run.Set(0, 1);
            run.Process(100);
            run.Set(0, 0);
            run.Process(100);
            run.Set(0, 1);
            run.Process(2048);
        }),
        new("reset", run =>
        {
            run.Tempo(Bpm);
            run.Set(0, 1);
            run.Process(2048, 2048);
            run.Reset();
            run.Process(100, 100, 100, 960);
            run.Set(0, 1);
            run.Process(2048);
            run.Reset();
            run.Process(1024);
            run.Set(0, 1);
            run.Process(1024);
        }),
        new("mix", run =>
        {
            run.Tempo(Bpm);
            run.Set(0, 1);
            run.Process(1024);
            foreach (double value in (double[])[0.5, 0, double.NaN, 1])
            {
                run.Set(Mix, value);
                run.Process(960);
            }
        }),
        new("timing", run =>
        {
            run.Set(0, 1);
            run.Process(960);         // the default tempo
            run.Tempo(Bpm);
            run.Set(1, shortest);
            run.Process(2048, 960);
            run.Set(1, usual);        // changed while held
            run.Process(2048, 960);
            run.Set(1, longest);
            run.Process(2048);
            run.Set(1, longest * 10); // clamped
            run.Process(960);
            run.Set(1, shortest / 10);
            run.Process(960);
            run.Tempo(0);             // not a tempo: the default
            run.Process(960);
            run.Tempo(1200);
            run.Process(2048, 2048);
        }),
        new("off-from-start", run => run.Process(512, 512)),
    ];

    private IReadOnlyList<EffectVectorCase> Trim() =>
    [
        new("knob", run =>
        {
            run.Process(512);
            foreach (double position in (double[])[0, 0.25, 0.75, 1, -3, 9, double.NaN, 0.5])
            {
                run.Set(1, position);
                run.Process(100, 960);
            }
            run.Process(4096); // settles onto unity
            run.Process(512);
        }),
        new("auto-gain", run =>
        {
            foreach (double db in (double[])[-6, 12, 100, -100, double.NaN, 0])
            {
                run.Set(2, db);
                run.Process(100, 960);
            }
            run.Set(1, 0.7);
            run.Set(2, -3);
            run.Process(2048);
        }),
        new("reset-and-mix", run =>
        {
            run.Set(1, 0.8);
            run.Process(1024);
            run.Reset();
            run.Process(100, 1000);
            run.Set(Mix, 0.5);
            run.Process(960);
            run.Set(Mix, 0);
            run.Process(960);
        }),
    ];

    private IReadOnlyList<EffectVectorCase> Eq() =>
    [
        new("bands", run =>
        {
            run.Process(512);
            foreach (int band in (int[])[0, 1, 2])
            {
                run.Set(band, 0);
                run.Process(960);
                run.Set(band, 2);
                run.Process(960);
                run.Set(band, 1);
                run.Process(960, 960, 960);
            }
            run.Process(2048, 2048);
        }),
        new("all-killed", run =>
        {
            run.Set(0, 0);
            run.Set(1, 0);
            run.Set(2, 0);
            run.Process(1, 7, 960, 2048, 4096);
            run.Set(0, 1);
            run.Set(1, 1);
            run.Set(2, 1);
            run.Process(4096, 4096, 512);
        }),
        new("reset-and-mix", run =>
        {
            run.Set(0, 0.3);
            run.Set(2, 1.7);
            run.Process(1024);
            run.Reset();
            run.Process(100, 1000);
            run.Set(Mix, 0.5);
            run.Process(960);
            run.Set(Mix, 0);
            run.Process(960, 960);
            run.Set(Mix, 1);
            run.Process(960);
        }),
    ];

    private IReadOnlyList<EffectVectorCase> ColorFilter() =>
    [
        new("positions", run =>
        {
            run.Process(512);
            foreach (double position in (double[])[0, 0.1, 0.3, 0.479, 0.5, 0.521, 0.7, 0.9, 1, 0.25, 0.75, 0.48, 0.52, -2, 5])
            {
                run.Set(0, position);
                run.Process(512);
            }
        }),
        new("small-moves", run =>
        {
            run.Set(0, 0.2);
            run.Process(512);
            run.Set(0, 0.2005); // too small to redesign
            run.Process(512);
            run.Set(0, 0.202);
            run.Process(512);
            run.Set(0, double.NaN);
            run.Process(512);
        }),
        new("reset-and-mix", run =>
        {
            run.Set(0, 0.2);
            run.Process(2048, 2048);
            run.Reset();
            run.Process(100, 1000);
            run.Set(Mix, 0.5);
            run.Process(960);
            run.Set(Mix, 0);
            run.Process(960, 960);
            run.Set(Mix, 1);
            run.Process(960);
            run.Set(0, 0.5);
            run.Process(512);
            run.Set(0, 0.8);
            run.Process(2048, 4096);
        }),
    ];

    private IReadOnlyList<EffectVectorCase> Crush() =>
    [
        new("on-off-mid-stream", run =>
        {
            run.Process(512);
            run.Set(0, 1);
            run.Process(512, 333, 1, 2048);
            run.Set(0, 0);
            run.Process(100, 1500, 4096, 512);
        }),
        new("amount", run =>
        {
            run.Set(0, 1);
            foreach (double amount in (double[])[0, 1, 0.3, 7, -1, double.NaN])
            {
                run.Set(1, amount);
                run.Process(960, 960);
            }
        }),
        new("reset-and-mix", run =>
        {
            run.Set(0, 1);
            run.Set(1, 0.8);
            run.Process(1024);
            run.Reset();
            run.Process(100, 1000);
            run.Set(0, 1);
            run.Set(Mix, 0.5);
            run.Process(960);
            run.Set(Mix, 0);
            run.Process(960);
        }),
    ];

    private IReadOnlyList<EffectVectorCase> Trans() =>
    [
        new("free-running", run =>
        {
            run.Process(512);
            run.Grid(0, 60 / Bpm);
            run.Set(0, 1);
            run.Process(2048, 2048, 333, 4096);
            run.Set(1, 1.0 / 16);
            run.Process(2048);
            run.Set(1, 1);
            run.Process(2048, 4096);
            run.Set(1, 100);
            run.Process(960);
            run.Set(1, double.NaN);
            run.Process(960);
            run.Set(0, 0);
            run.Process(100, 960);
        }),
        new("clocked", run =>
        {
            run.Grid(0.01, 60 / Bpm);
            run.Set(0, 1);
            long position = 0;
            foreach (float speed in (float[])[1f, 1f, 1.5f, 0.5f, 0f, -1f, 1f])
            {
                position = Math.Max(0, position + (long)(960 * speed));
                run.Clock(position, speed);
                run.Process(960);
            }
            run.Clock(100, 1f); // before the anchor
            run.Process(960);
            run.Grid(null, 0);  // no grid: the default one
            run.Clock(48_000, 1f);
            run.Process(2048);
        }, Clock: true),
        new("reset-and-mix", run =>
        {
            run.Grid(0, 60 / Bpm);
            run.Set(0, 1);
            run.Process(2048);
            run.Reset();
            run.Process(100, 1000);
            run.Set(0, 1);
            run.Set(Mix, 0.5);
            run.Process(2048);
            run.Set(Mix, 0);
            run.Process(960);
        }),
    ];
}
