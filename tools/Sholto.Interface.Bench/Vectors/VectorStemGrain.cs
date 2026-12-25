using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>One grain-stem case.</summary>
internal sealed class VectorStemGrain(VectorCase recording, VectorNumbers numbers, StemMixGrainSource source)
{
    private readonly VectorCase _recording = recording;
    private readonly VectorNumbers _numbers = numbers;
    private readonly StemMixGrainSource _source = source;

    public void SetMix(float g0, float g1, float g2, float g3, bool looping, long loopStartFrame, long loopEndFrame, int fadeFrames)
    {
        _source.SetMix(g0, g1, g2, g3, looping, loopStartFrame, loopEndFrame, fadeFrames);
        var step = _recording.Step("set_mix");
        step["gains"] = _numbers.List(g0, g1, g2, g3);
        step["looping"] = looping;
        step["loopStartFrame"] = loopStartFrame;
        step["loopEndFrame"] = loopEndFrame;
        step["fadeFrames"] = fadeFrames;
    }

    public void Read(long startFrame, int frames)
    {
        var buffer = new float[frames * 2];
        buffer.AsSpan().Fill(9f);
        _source.ReadFrames(startFrame, buffer);
        var step = _recording.Step("read");
        step["startFrame"] = startFrame;
        step["frames"] = frames;
        step["out"] = _recording.Slice(buffer);
    }
}
