namespace Sholto.App.ExternalTools.Realtime;

/// <summary>Looks at the running PipeWire and says whether its audio threads are real-time. Read once at boot.</summary>
public interface IRealtimeAudioProbe
{
    RealtimeAudioReport Probe();
}
