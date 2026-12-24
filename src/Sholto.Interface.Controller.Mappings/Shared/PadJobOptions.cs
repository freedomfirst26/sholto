namespace Sholto.Interface.Controller.Mappings.Shared;

/// <summary>What the pads of each page do in Sholto, whichever controller they are on: see <see cref="PadJobs"/>.
/// Pad numbers are 0-based.</summary>
public sealed class PadJobOptions
{
    /// <summary>Beats each BEAT JUMP pad moves the playhead by; negative = back.</summary>
    public double[] BeatJumpBeats { get; set; } = [-16, 16, -32, 32, -64, 64, -128, 128];

    /// <summary>Beats of the loop each BEAT LOOP pad toggles.</summary>
    public double[] BeatLoopBeats { get; set; } = [0.25, 0.5, 1, 2, 4, 8, 16, 32];

    /// <summary>The SAMPLER pads that mute a stem.</summary>
    public int StemVocalsPad { get; set; } = 0;
    public int StemInstrumentalPad { get; set; } = 1;
    public int StemDrumsPad { get; set; } = 2;

    /// <summary>The SAMPLER pads that solo a stem.</summary>
    public int StemSoloVocalsPad { get; set; } = 4;
    public int StemSoloInstrumentalPad { get; set; } = 5;
    public int StemSoloDrumsPad { get; set; } = 6;
}
