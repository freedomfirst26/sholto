using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests;

/// <summary>An <see cref="IMidiPortOpener"/> over a set of plugged-in devices, by name; a test may add and remove them.
/// It records each device opened.</summary>
public sealed class NamedMidiPortOpener : IMidiPortOpener
{
    private readonly ModelNameMatcher _names = new();

    public Dictionary<string, FakeRawMidiPort> PluggedIn { get; } = [];

    public List<string> Opened { get; } = [];

    public IRawMidiPort? Open(string deviceName)
    {
        foreach (var (name, port) in PluggedIn)
            if (_names.Matches(name, deviceName))
            {
                Opened.Add(name);
                return port;
            }
        return null;
    }
}
