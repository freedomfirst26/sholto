using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests;

/// <summary>An <see cref="IMidiPortOpener"/> over a set of plugged-in devices, by name; a test may add and remove them.
/// It records each device opened.</summary>
public sealed class NamedMidiPortOpener : IMidiPortOpener
{
    public Dictionary<string, FakeRawMidiPort> PluggedIn { get; } = [];

    public List<string> Opened { get; } = [];

    public IRawMidiPort? Open(string deviceName)
    {
        foreach (var (name, port) in PluggedIn)
            if (name.Contains(deviceName, StringComparison.OrdinalIgnoreCase))
            {
                Opened.Add(name);
                return port;
            }
        return null;
    }
}
