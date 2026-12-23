namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Writes deterministic test tracks, so the load-stall scenario needs no music library.</summary>
public interface ISyntheticTrackWriter
{
    /// <summary>Writes a 16-bit stereo 48 kHz WAV of <paramref name="seconds"/> to <paramref name="path"/>; <paramref name="seed"/>
    /// picks the tones and noise, so stems written with different seeds differ.</summary>
    void Write(string path, double seconds, int seed);

    /// <summary>Writes the sum of the tracks <see cref="Write"/> makes of <paramref name="seeds"/>, sample for sample: a track whose
    /// stems those are.</summary>
    void WriteSum(string path, double seconds, IReadOnlyList<int> seeds);
}
