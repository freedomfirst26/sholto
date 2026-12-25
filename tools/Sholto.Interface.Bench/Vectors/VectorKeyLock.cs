using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>One key-lock case: the stretcher, and the playhead it carries.</summary>
internal sealed class VectorKeyLock(VectorCase recording, VectorNumbers numbers, KeyLockStretcher stretcher, IGrainSource source)
{
    private readonly VectorCase _recording = recording;
    private readonly VectorNumbers _numbers = numbers;
    private readonly KeyLockStretcher _stretcher = stretcher;
    private readonly IGrainSource _source = source;

    public double Position { get; set; }

    public void Reset()
    {
        _stretcher.Reset();
        _recording.Step("reset");
    }

    public void Render(int frames, float startSpeed, float endSpeed)
    {
        var buffer = new float[frames * 2];
        var step = _recording.Step("render");
        step["frames"] = frames;
        step["position"] = _numbers.Of(Position);
        step["startSpeed"] = _numbers.Of(startSpeed);
        step["endSpeed"] = _numbers.Of(endSpeed);

        double position = Position;
        step["written"] = _stretcher.Render(_source, buffer, ref position, startSpeed, endSpeed);
        Position = position;
        step["positionAfter"] = _numbers.Of(position);
        step["out"] = _recording.Slice(buffer);
    }
}
