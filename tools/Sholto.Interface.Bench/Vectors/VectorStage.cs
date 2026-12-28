using Sholto.App.Audio.Effects;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>One fx-stage case.</summary>
internal sealed class VectorStage(VectorCase recording, VectorNumbers numbers, EffectOutputStage stage, StageProbe probe,
    float[] input, int channels)
{
    private readonly VectorCase _recording = recording;
    private readonly VectorNumbers _numbers = numbers;
    private readonly EffectOutputStage _stage = stage;
    private readonly StageProbe _probe = probe;
    private readonly float[] _input = input;
    private readonly int _channels = channels;
    private int _cursor;

    public void Mix(double value)
    {
        _stage.SetMix(value);
        _recording.Step("set_mix")["value"] = _numbers.Of(value);
    }

    public void Reset()
    {
        _stage.RequestReset();
        _recording.Step("reset");
    }

    public void Process(int frames)
    {
        int count = frames * _channels;
        if (_cursor + count > _input.Length) _cursor = 0;
        var buffer = _input.AsSpan(_cursor, count).ToArray();
        _stage.Process(buffer, _channels, _probe);

        var step = _recording.Step("process");
        step["frames"] = frames;
        step["inputOffset"] = _cursor;
        step["resets"] = _probe.Resets;
        step["out"] = _recording.Slice(buffer);
        _cursor += count;
    }
}
