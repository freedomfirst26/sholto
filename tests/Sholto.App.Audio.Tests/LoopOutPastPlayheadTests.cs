using Sholto.Data.Loops;
using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>LOOP OUT moved behind the playhead of a playing deck, on a real deck with stems: the audio thread brings it
/// back into the shorter loop by whole loop lengths, so it stays on the beat.</summary>
public sealed class LoopOutPastPlayheadTests
{
    [Theory]
    [InlineData(false, 1.0)]
    [InlineData(true, 0.98)]
    public void A_playing_deck_past_the_new_loop_out_carries_on_inside_the_loop_in_phase(bool keyLock, double speed)
    {
        using var rig = new LoopNudgeRig(withMagnet: false);
        rig.StartBoth(5.0, keyLock, speed);
        rig.Render(0.5);
        rig.Deck2.EnableBeatLoop(4);
        rig.Render(2.5);
        double startSec = rig.Deck2.ActiveLoop!.Value.StartSample / 2.0 / LoopNudgeRig.Rate;

        rig.Core.ManualLoop.MoveEdge(1, LoopEdge.Out, startSec + 4 * 60.0 / LoopNudgeRig.Bpm);
        var loop = rig.Deck2.ActiveLoop!.Value;
        long period = loop.LengthSamples / 2;
        long offset = rig.Offset(period);
        rig.Render(0.3);

        Assert.InRange(rig.Deck2.PositionFrames * 2, loop.StartSample, loop.EndSample - 1);
        Assert.InRange(rig.Offset(period) - offset, -2, 2);   // still in time with deck 1
    }
}
