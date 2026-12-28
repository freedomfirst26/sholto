namespace Sholto.App.Audio.Playback;

/// <summary>A deck playback that can play a file straight off disk (Bench; only the SoundFlow backend).</summary>
public interface IStreamingDeckPlayback : IDeckPlayback
{
    /// <summary>Puts <paramref name="filePath"/> on the deck, streaming; returns its length in frames (0 when unknown).</summary>
    long LoadStreaming(string filePath);
}
