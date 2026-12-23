using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Decks;

/// <summary>The running loop's edges in track seconds, for any <see cref="IDeckLooping"/>.</summary>
public static class DeckLoopingExtensions
{
    private const double SamplesPerFrame = AudioFileDecoder.TargetChannels;

    /// <summary>The running loop's start in track seconds, or null with no loop.</summary>
    public static double? ActiveLoopStartSec(this IDeckLooping looping) => looping.ActiveLoop is { } region ? region.StartSample.ToTrackSeconds() : null;

    /// <summary>The running loop's end in track seconds, or null with no loop.</summary>
    public static double? ActiveLoopEndSec(this IDeckLooping looping) => looping.ActiveLoop is { } region ? region.EndSample.ToTrackSeconds() : null;

    /// <summary>Interleaved stereo samples to track seconds, the conversion the loop events use.</summary>
    private static double ToTrackSeconds(this long interleavedSample) =>
        interleavedSample / SamplesPerFrame / AudioFileDecoder.TargetSampleRate;
}
