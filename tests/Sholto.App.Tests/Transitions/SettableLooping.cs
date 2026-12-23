using Sholto.App.Audio.Decks;


namespace Sholto.App.Tests.Transitions;

/// <summary>A deck's loop the test engages directly (the real one needs stems loaded); halving and doubling do
/// nothing.</summary>
internal sealed class SettableLooping : IDeckLooping
{
    private const int SampleRate = 48000;

    public LoopRegion? ActiveLoop { get; private set; }

    public event Action<LoopRegion?>? LoopChanged;

    public double? ActiveLoopBeats { get; private set; }

    public void EnableBeatLoop(int bars)
    {
    }

    public void EnableBeatLoopBeats(double beats)
    {
    }

    public void ResizeOrToggleBeatLoopBeats(double beats)
    {
    }

    public void HalveLoop()
    {
    }

    public void DoubleLoop()
    {
    }

    public void ResizeLoop(double startSec, double endSec, double? lengthBeats)
    {
    }

    public void ExitLoop()
    {
        ActiveLoop = null;
        ActiveLoopBeats = null;
        LoopChanged?.Invoke(null);
    }

    public void EngageLoop(double startSec, double endSec, double? lengthBeats)
    {
        ActiveLoop = new LoopRegion((long)(startSec * SampleRate), (long)(endSec * SampleRate));
        ActiveLoopBeats = lengthBeats;
        LoopChanged?.Invoke(ActiveLoop);
    }
}
