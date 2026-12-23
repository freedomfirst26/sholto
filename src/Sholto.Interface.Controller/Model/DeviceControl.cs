namespace Sholto.Interface.Controller.Model;

/// <summary>A control the DJ physically interacts with: a <see cref="Fader"/>
/// (continuous) or a <see cref="Button"/> (discrete — buttons, pads). Every
/// control has a name for logging and identity.</summary>
public abstract class DeviceControl(string name) : Component
{
    public string Name { get; } = name;
}
