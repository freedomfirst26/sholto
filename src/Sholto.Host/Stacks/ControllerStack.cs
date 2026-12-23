using Sholto.App.Audio.Output;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Host.Stacks;

/// <summary>The controller-side collaborators: mapping registry, the controller's own
/// sound card, and the MIDI connection over the registry.</summary>
public sealed class ControllerStack(
    IControllerMappings mappingRegistry,
    IControllerSoundCard soundCard,
    IMidiConnection midi)
{
    public IControllerMappings MappingRegistry { get; } = mappingRegistry;
    public IControllerSoundCard SoundCard { get; } = soundCard;
    public IMidiConnection Midi { get; } = midi;
}
