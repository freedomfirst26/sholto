using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.Controller.Gestures;

/// <summary>The controller as an input interface: turns what the DJ does on the hardware into commands
/// on the data bus. Gestures are private to it. Told when the guide opens (<see cref="InspectModeChanged"/>), it lets go of every
/// control the DJ is holding.</summary>
public interface IControllerInput : IEventHandler<InspectModeChanged>
{
    /// <summary>Start listening to the control surface and ticking the browse-hold timer.</summary>
    void Start();
}
