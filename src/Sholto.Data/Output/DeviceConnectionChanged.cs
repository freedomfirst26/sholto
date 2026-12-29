using Sholto.Data.Messaging;

namespace Sholto.Data.Output;

/// <summary>The controller's USB connection state. State: a late subscriber is told the current state.</summary>
/// <param name="Connected">Whether a controller is connected now.</param>
/// <param name="DeviceName">The model that is connected, or was last; null until one has been.</param>
/// <param name="IsExperimental">Support for that model has not been confirmed on a real unit.</param>
public readonly record struct DeviceConnectionChanged(bool Connected, string? DeviceName = null, bool IsExperimental = false) : IStateEvent
{
    public int Slot => 0;
}
