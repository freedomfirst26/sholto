namespace Sholto.Interface.Bench.Scratch;

/// <summary>Winds a deck's top platter through the real controller path and measures how smoothly the audio moved.</summary>
public interface IScratchProbe
{
    /// <summary>Runs <paramref name="wind"/> and measures it; writes the rendered master to
    /// <paramref name="outWavPath"/> when given.</summary>
    ScratchProbeResult Run(ScratchProbeCase wind, string? outWavPath = null);
}
