using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>One sinc-read case: the reader, and the position it carries from call to call.</summary>
internal sealed class VectorSincRead(VectorCase recording, VectorNumbers numbers, PolyphaseSincReader reader,
    IGrainSource source, int maxSrcFrame)
{
    private readonly VectorCase _recording = recording;
    private readonly VectorNumbers _numbers = numbers;
    private readonly PolyphaseSincReader _reader = reader;
    private readonly IGrainSource _source = source;

    public double SrcFrame { get; set; }

    public double BoundaryFrame { get; set; } = maxSrcFrame;

    public int MaxSrcFrame { get; set; } = maxSrcFrame;

    public void Read(int maxFrames, float startSpeed, float endSpeed, int rampOffset = 0, int? rampFrames = null)
    {
        var buffer = new float[maxFrames * 2];
        var step = _recording.Step("read");
        step["maxFrames"] = maxFrames;
        step["startSpeed"] = _numbers.Of(startSpeed);
        step["endSpeed"] = _numbers.Of(endSpeed);
        step["rampOffset"] = rampOffset;
        step["rampFrames"] = rampFrames ?? maxFrames;
        step["srcFrame"] = _numbers.Of(SrcFrame);
        step["boundaryFrame"] = _numbers.Of(BoundaryFrame);
        step["maxSrcFrame"] = MaxSrcFrame;

        double position = SrcFrame;
        step["written"] = _reader.Read(_source, buffer, maxFrames, startSpeed, endSpeed, rampOffset, rampFrames ?? maxFrames,
            ref position, BoundaryFrame, MaxSrcFrame);
        SrcFrame = position;
        step["srcFrameAfter"] = _numbers.Of(position);
        step["out"] = _recording.Slice(buffer);
    }
}
