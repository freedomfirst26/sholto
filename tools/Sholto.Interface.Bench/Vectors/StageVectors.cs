using System.Text.Json.Nodes;
using Sholto.App.Audio.Effects;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class StageVectors(VectorSignals signals, RouterFixtureFactory formats) : IVectorUnit
{
    private const int Frames = 4_096;
    private const int Channels = 2;

    private readonly VectorSignals _signals = signals;
    private readonly RouterFixtureFactory _formats = formats;

    public string Name => "fx-stage";

    public void Export(VectorUnitWriter writer)
    {
        float[] input = _signals.Stereo(Frames, 14);
        string file = writer.Signal("input", input);

        foreach (bool skip in (bool[])[false, true])
        {
            string suffix = skip ? "-skip" : "";

            var mix = Open(writer, "mix" + suffix, file, input, skip);
            mix.Process(100);
            foreach (double value in (double[])[0.5, 0, 0.25, double.NaN, 7, -1, 1])
            {
                mix.Mix(value);
                mix.Process(100);
                mix.Process(500);
            }

            var reset = Open(writer, "reset" + suffix, file, input, skip);
            reset.Process(100);
            reset.Reset();
            reset.Process(100);   // fading out
            reset.Reset();        // absorbed: the DSP has not been reset yet
            reset.Process(100);
            reset.Process(100);   // fading in
            reset.Reset();        // fades out again from where it is
            reset.Process(50);
            reset.Process(1000);
            reset.Reset();
            reset.Process(1000);  // out, reset and a silent rest in one buffer
            reset.Process(1000);

            var both = Open(writer, "reset-while-mixed" + suffix, file, input, skip);
            both.Mix(0.3);
            both.Process(100);
            both.Reset();
            both.Process(700);
            both.Process(700);
            both.Mix(0);
            both.Process(700);
            both.Reset();
            both.Process(700);
            both.Process(700);
        }
    }

    private VectorStage Open(VectorUnitWriter writer, string name, string file, float[] input, bool skip)
    {
        var one = writer.Case(name, new JsonObject { ["input"] = file, ["channels"] = Channels, ["skipDspAtMixZero"] = skip });
        return new VectorStage(one, writer.Numbers, new EffectOutputStage(_formats.Format(Channels)),
            new StageProbe(Channels, skip), input, Channels);
    }
}
