using Sholto.App.Audio.Mixing;
using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>A stand-in deck's sound: a stereo signal played once, at unity gain.</summary>
internal sealed class SignalComponent : SoundComponent
{
    private readonly float[] _signal;
    private int _cursor;

    public SignalComponent(SfEngine engine, AudioFormat format, float[] signal)
        : base(engine, format)
    {
        _signal = signal;
        this.UseUnityGain();
    }

    public override string Name { get; set; } = "VectorSignal";

    protected override void GenerateAudio(Span<float> buffer, int channels)
    {
        int count = Math.Max(0, Math.Min(buffer.Length, _signal.Length - _cursor));
        _signal.AsSpan(_cursor, count).CopyTo(buffer);
        buffer[count..].Clear();
        _cursor += buffer.Length;
    }
}
