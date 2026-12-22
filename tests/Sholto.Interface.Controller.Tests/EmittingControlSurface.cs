using Sholto.Data.Surface;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

/// <summary>A control surface that emits whatever the test hands it.</summary>
internal sealed class EmittingControlSurface : IControlSurface
{
    public event Action<ControllerEvent>? Action;
    public event Action<bool>? ConnectionChanged;

    public bool IsConnected => true;

    public void Emit(ControllerEvent evt) => Action?.Invoke(evt);

    /// <summary>The USB cable dropped (false) or came back (true).</summary>
    public void EmitConnection(bool connected) => ConnectionChanged?.Invoke(connected);

    public bool Connect() => true;
    public void SetPlayLight(int deck, bool on) { }
    public void SetBeatSyncLight(int deck, bool on) { }
    public void SetLoopLights(int deck, bool inOn, bool outOn) { }
    public void SetTrackLoadedLight(int deck, bool on) { }
    public void SetLevelMeter(int deck, double level) { }
    public void SetPadLight(int deck, PadPage page, int pad, PadLight light) { }
    public void SetHeadphoneCueLight(int deck, bool on) { }
    public void SetTransportCueLight(int deck, bool on) { }
    public void SetMasterCueLight(bool on) { }
    public void SetBeatFxLight(bool on) { }
    public void SetPadPage(int deck, PadPage page) { }
    public void Dispose() { }
}
