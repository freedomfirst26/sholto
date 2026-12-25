using System.Text.Json.Nodes;
using Sholto.App.Audio.Effects;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>The cases of one effect, each run against a fresh instance of it.</summary>
internal sealed class EffectVectors(string name, Func<AudioFormat, DeckEffect> build, Func<VectorNumbers, JsonObject> options,
    IReadOnlyList<EffectVectorCase> cases, VectorSignals signals, RouterFixtureFactory formats) : IVectorUnit
{
    // The last quarter is silent, so tails and filters ring out into it.
    private const int Frames = 8_192;
    private const int SilentFrom = 6_144;
    private const int Channels = 2;

    private readonly Func<AudioFormat, DeckEffect> _build = build;
    private readonly Func<VectorNumbers, JsonObject> _options = options;
    private readonly IReadOnlyList<EffectVectorCase> _cases = cases;
    private readonly VectorSignals _signals = signals;
    private readonly RouterFixtureFactory _formats = formats;

    public string Name { get; } = name;

    public void Export(VectorUnitWriter writer)
    {
        float[] input = _signals.WithSilence(Frames, 15, SilentFrom, Frames);
        string file = writer.Signal("input", input);

        foreach (var one in _cases)
        {
            var effect = _build(_formats.Format(Channels));
            var setup = _options(writer.Numbers);
            setup["input"] = file;
            setup["channels"] = Channels;
            setup["effectId"] = effect.EffectId;

            TransClock? clock = null;
            if (effect is TransEffect trans)
            {
                setup["clock"] = one.Clock;
                if (one.Clock)
                {
                    var attached = clock = new TransClock();
                    trans.AttachClock(() => attached.PositionFrames, () => attached.Speed);
                }
            }

            one.Script(new EffectRun(writer.Case(one.Name, setup), writer.Numbers, effect, input, Channels, clock));
        }
    }
}
