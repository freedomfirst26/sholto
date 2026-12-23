using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;


namespace Sholto.App.Tests.Decks;

/// <summary>An <see cref="IDeckLooping"/> that keeps a loop of <see cref="SamplesPerBar"/> samples a bar
/// from sample 0, halves, doubles and resizes it, and records every call, so what a command asked of the deck
/// can be measured. <see cref="EngageLoop"/> and <see cref="ResizeLoop"/> are recorded with their
/// arguments, and <see cref="ActiveLoop"/> and <see cref="ActiveLoopBeats"/> are settable so a test can script
/// the loop it starts from.</summary>
internal sealed class RecordingLooping : IDeckLooping
{
    public const long SamplesPerBar = 192_000;   // 2 s of stereo at 48 kHz: 120 BPM

    public List<string> Calls { get; } = [];
    public List<(double StartSec, double EndSec, double? LengthBeats)> Engages { get; } = [];
    public List<(double StartSec, double EndSec, double? LengthBeats)> Resizes { get; } = [];
    public LoopRegion? ActiveLoop { get; set; }
    public double? ActiveLoopBeats { get; set; }

    public event Action<LoopRegion?>? LoopChanged;

    public void EnableBeatLoop(int bars) => EnableBeatLoopBeats(bars * 4.0);

    /// <summary>Recorded in bars, whichever way it was asked for.</summary>
    public void EnableBeatLoopBeats(double beats)
    {
        Calls.Add($"enable {beats / 4}");
        SetBeats(ActiveLoop is null ? beats : null);
    }

    public void ResizeOrToggleBeatLoopBeats(double beats)
    {
        if (ActiveLoop is null) { EnableBeatLoopBeats(beats); return; }
        if (ActiveLoopBeats == beats) { ExitLoop(); return; }
        Calls.Add($"resize to {beats} beats");
        SetBeats(beats);
    }

    /// <summary>A loop of <paramref name="beats"/> beats from the running loop-in (sample 0 with none), or no loop.</summary>
    private void SetBeats(double? beats)
    {
        var start = ActiveLoop?.StartSample ?? 0;
        ActiveLoop = beats is { } b ? new LoopRegion(start, start + (long)(b * SamplesPerBar / 4)) : null;
        ActiveLoopBeats = beats;
        LoopChanged?.Invoke(ActiveLoop);
    }

    public void HalveLoop()
    {
        Calls.Add("halve");
        if (ActiveLoop is { } r)
        {
            ActiveLoop = r with { EndSample = r.StartSample + r.LengthSamples / 2 };
            ActiveLoopBeats /= 2;
        }
    }

    public void DoubleLoop()
    {
        Calls.Add("double");
        if (ActiveLoop is { } r)
        {
            ActiveLoop = r with { EndSample = r.StartSample + r.LengthSamples * 2 };
            ActiveLoopBeats *= 2;
        }
    }

    public void ExitLoop()
    {
        Calls.Add("exit");
        ActiveLoop = null;
        ActiveLoopBeats = null;
    }

    public void EngageLoop(double startSec, double endSec, double? lengthBeats)
    {
        Calls.Add($"engage {startSec} {endSec} {lengthBeats}");
        Engages.Add((startSec, endSec, lengthBeats));
        ActiveLoop = Region(startSec, endSec);
        ActiveLoopBeats = lengthBeats;
        LoopChanged?.Invoke(ActiveLoop);
    }

    public void ResizeLoop(double startSec, double endSec, double? lengthBeats)
    {
        Calls.Add($"resize {startSec} {endSec} {lengthBeats}");
        Resizes.Add((startSec, endSec, lengthBeats));
        if (ActiveLoop is null) return;
        ActiveLoop = Region(startSec, endSec);
        ActiveLoopBeats = lengthBeats;
        LoopChanged?.Invoke(ActiveLoop);
    }

    /// <summary>Track seconds to an interleaved-stereo region, as the real loop engine stores it.</summary>
    private LoopRegion Region(double startSec, double endSec) =>
        new((long)Math.Round(startSec * AudioFileDecoder.TargetSampleRate) * 2,
            (long)Math.Round(endSec * AudioFileDecoder.TargetSampleRate) * 2);
}
