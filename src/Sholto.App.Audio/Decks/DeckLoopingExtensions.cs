using Sholto.App.Audio.Decoding;
using Sholto.Music;

namespace Sholto.App.Audio.Decks;

public static class DeckLoopingExtensions
{
    // Halving a bar this many times reaches 1/1024 of a beat; nothing a pad asks for is shorter.
    private const int MaxHalvings = 12;
    // A ratio of 2^12 or more is further than any two pad lengths (1/4 to 32 beats) apart.
    private const int MaxResizeSteps = 12;
    private const double SamplesPerFrame = AudioFileDecoder.TargetChannels;

    /// <summary>Engage a loop of <paramref name="beats"/> beats, or exit the active loop, as
    /// <see cref="IDeckLooping.EnableBeatLoop"/>. Whole bars (a multiple of four beats) are <see cref="IDeckLooping.EnableBeatLoop"/>
    /// itself. A shorter power-of-two length (2, 1, 1/2, 1/4 … beats) engages a one-bar loop and halves it
    /// down to that length, so its loop-in is snapped exactly as a bar loop's is. Any other length is
    /// ignored.</summary>
    public static void EnableBeatLoopBeats(this IDeckLooping looping, double beats)
    {
        if (!(beats > 0)) return;
        if (beats >= CommonTime.BeatsPerBar)
        {
            var bars = beats / CommonTime.BeatsPerBar;
            if (bars == Math.Floor(bars) && bars <= int.MaxValue) looping.EnableBeatLoop((int)bars);
            return;
        }

        var halvings = 0;
        double length = CommonTime.BeatsPerBar;
        while (length > beats && halvings < MaxHalvings)
        {
            length /= 2;
            halvings++;
        }
        if (length != beats) return;

        looping.EnableBeatLoop(1);
        // No loop now: either one was running and that press exited it, or the deck could not loop yet.
        if (looping.ActiveLoop is null) return;
        for (var i = 0; i < halvings; i++) looping.HalveLoop();
    }

    /// <summary>A BEAT LOOP pad of <paramref name="beats"/> beats: with no loop running it engages one as
    /// <see cref="EnableBeatLoopBeats"/>; with a loop of that length running it exits it; with a loop of
    /// another length running it resizes that loop to <paramref name="beats"/> from the same loop-in, by
    /// halving or doubling it. Every pad length is a power of two, so the ratio is too; if the running
    /// length is unknown or the ratio is not a power of two, the loop exits and the new length engages.</summary>
    public static void ResizeOrToggleBeatLoopBeats(this IDeckLooping looping, double beats)
    {
        if (!(beats > 0)) return;
        if (looping.ActiveLoop is null) { looping.EnableBeatLoopBeats(beats); return; }

        var current = looping.ActiveLoopBeats;
        if (current == beats) { looping.ExitLoop(); return; }

        var steps = current is > 0 ? Math.Log2(beats / current.Value) : double.NaN;
        var whole = Math.Round(steps);
        if (double.IsNaN(steps) || Math.Abs(whole) >= MaxResizeSteps || current!.Value * Math.Pow(2, whole) != beats)
        {
            looping.ExitLoop();
            looping.EnableBeatLoopBeats(beats);
            return;
        }

        for (var i = 0; i < Math.Abs(whole); i++)
        {
            if (whole > 0) looping.DoubleLoop();
            else looping.HalveLoop();
        }
    }

    /// <summary>The running loop's start in track seconds, or null with no loop.</summary>
    public static double? ActiveLoopStartSec(this IDeckLooping looping) => looping.ActiveLoop is { } region ? region.StartSample.ToTrackSeconds() : null;

    /// <summary>The running loop's end in track seconds, or null with no loop.</summary>
    public static double? ActiveLoopEndSec(this IDeckLooping looping) => looping.ActiveLoop is { } region ? region.EndSample.ToTrackSeconds() : null;

    /// <summary>Interleaved stereo samples to track seconds, the conversion the loop events use.</summary>
    private static double ToTrackSeconds(this long interleavedSample) =>
        interleavedSample / SamplesPerFrame / AudioFileDecoder.TargetSampleRate;
}
