using Sholto.App.Audio.Decks;


namespace Sholto.App.Tests.Decks.Loops;

/// <summary>A loop engine on a deck with no stems: every loop is refused, so no loop ever runs. Counts the
/// engage attempts.</summary>
internal sealed class RefusingLooping : IDeckLooping
{
    public int EngageAttempts { get; private set; }
    public LoopRegion? ActiveLoop => null;
    public double? ActiveLoopBeats => null;

    public event Action<LoopRegion?>? LoopChanged { add { } remove { } }

    public void EnableBeatLoop(int bars) { }
    public void EnableBeatLoopBeats(double beats) { }
    public void ResizeOrToggleBeatLoopBeats(double beats) { }
    public void HalveLoop() { }
    public void DoubleLoop() { }
    public void ExitLoop() { }
    public void EngageLoop(double startSec, double endSec, double? lengthBeats) => EngageAttempts++;
    public void ResizeLoop(double startSec, double endSec, double? lengthBeats) { }
}
