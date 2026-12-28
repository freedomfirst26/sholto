using System.Text.Json.Nodes;
using SoundFlow.Backends.MiniAudio;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class RouterMixVectors(VectorSignals signals, RouterFixtureFactory routers) : IVectorUnit
{
    private const int Frames = 600;

    private readonly VectorSignals _signals = signals;
    private readonly RouterFixtureFactory _routers = routers;

    public string Name => "router-mix";

    public void Export(VectorUnitWriter writer)
    {
        var n = writer.Numbers;
        // Six floats a frame, the widest layout used below.
        float[] dest = _signals.Stereo(Frames * 3, 12, 0.3f);
        float[] stereo = _signals.Stereo(Frames, 13);
        string destFile = writer.Signal("dest", dest);
        string stereoFile = writer.Signal("stereo", stereo);

        using var engine = new MiniAudioEngine();
        var router = _routers.Create(engine, 4, []);

        foreach (int channels in (int[])[2, 3, 4, 6])
        {
            var one = writer.Case($"channels-{channels}", new JsonObject { ["dest"] = destFile, ["stereo"] = stereoFile });
            foreach (var (frames, master, cue) in new[]
                     {
                         (515, 1f, 1f), (480, 0.5f, 0f), (33, 0f, 0.7f), (7, 0.3f, 0.9f), (1, 2f, -1f), (0, 1f, 1f),
                     })
            {
                var buffer = dest.AsSpan(0, frames * channels).ToArray();
                router.MixDeckInto(buffer, stereo.AsSpan(0, frames * 2), frames, channels, master, cue);
                var step = one.Step("mix");
                step["channels"] = channels;
                step["frames"] = frames;
                step["masterGain"] = n.Of(master);
                step["cueGain"] = n.Of(cue);
                step["out"] = one.Slice(buffer);
            }
        }
    }
}
