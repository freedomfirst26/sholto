using Sholto.App.Audio.Output;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>One handover case: the feed and the two providers behind it.</summary>
internal sealed class VectorHandover(VectorCase recording, VectorNumbers numbers, HandoverFeed feed, ScratchDataProvider scratch,
    StemMixDataProvider stems)
{
    private readonly VectorCase _recording = recording;
    private readonly HandoverFeed _feed = feed;
    private readonly StemMixDataProvider _stems = stems;

    public VectorProvider Feed { get; } = new(recording, numbers, feed, "feed");

    public VectorProvider Scratch { get; } = new(recording, numbers, scratch, "scratch");

    public VectorProvider Stems { get; } = new(recording, numbers, stems, "stems");

    public void HandOver(bool now)
    {
        _feed.HandOverTo(_stems, now);
        var step = _recording.Step("hand_over");
        step["target"] = "feed";
        step["now"] = now;
        step["position"] = _feed.Position;
    }
}
