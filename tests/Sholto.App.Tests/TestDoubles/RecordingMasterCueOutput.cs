using Sholto.App.Mixer;
namespace Sholto.App.Tests.TestDoubles;

internal sealed class RecordingMasterCueOutput : IMasterCueOutput
{
    public bool Last { get; private set; }
    public int Calls { get; private set; }

    public double? LastHeadphoneMix { get; private set; }

    public void SetHeadphoneMix(double position) => LastHeadphoneMix = position;

    public void SetMasterCue(bool on)
    {
        Last = on;
        Calls++;
    }
}
