using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;


namespace Sholto.App.Tests.Decks;

/// <summary>An <see cref="IDeckLooping"/> that keeps a loop of whole bars of <see cref="SamplesPerBar"/>
/// samples from sample 0, halves and doubles it, and records every call, so the beat-length loop built on
/// top of it can be measured. <see cref="EngageLoop"/> and <see cref="ResizeLoop"/> are recorded with their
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

    public void EnableBeatLoop(int bars)
    {
        Calls.Add($"enable {bars}");
        ActiveLoop = ActiveLoop is null ? new LoopRegion(0, bars * SamplesPerBar) : null;
        ActiveLoopBeats = ActiveLoop is null ? null : bars * 4.0;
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
