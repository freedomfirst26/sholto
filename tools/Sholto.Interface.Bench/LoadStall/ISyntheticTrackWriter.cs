namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Writes deterministic test tracks, so the load-stall scenario needs no music library.</summary>
public interface ISyntheticTrackWriter
{
    /// <summary>Writes a 16-bit stereo 48 kHz WAV of <paramref name="seconds"/> to <paramref name="path"/>; each of
    /// <paramref name="seeds"/> picks tones and noise, so stems written with different seeds differ, and a track written with all of
    /// theirs is their sum.</summary>
    void Write(string path, double seconds, params int[] seeds);
}
