using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

/// <summary>What one device must do, written out a second time from the sources, apart from the device's options class.
/// Messages are given by their status byte (0x91 = a note on MIDI channel 2), as the sources print them.</summary>
public sealed class ExpectedMessages
{
    private const int NoteOn = 0x90;
    private const int ControlChange = 0xB0;

    public required string Name { get; init; }
    public string[] SoundCard { get; init; } = [];
    public byte[]? StartUp { get; init; }
    public byte LightOff { get; init; }

    public Dictionary<(int Channel, int Note), ControllerEvent> Presses { get; } = [];
    public Dictionary<(int Channel, int Note), ControllerEvent> Releases { get; } = [];
    public Dictionary<(int Channel, int Control), Func<int, ControllerEvent?>> Controls { get; } = [];
    public Dictionary<(int Deck, LightFunction Function), byte[]> Lights { get; } = [];
    public Dictionary<(int Deck, PadPage Page, int Pad), byte[]> PadLights { get; } = [];

    /// <summary>Runs <paramref name="add"/> for deck 1 (0) and deck 2 (1).</summary>
    public ExpectedMessages OnBothDecks(Action<ExpectedMessages, int> add)
    {
        for (var deck = 0; deck < 2; deck++) add(this, deck);
        return this;
    }

    /// <summary>A button that acts on its press only.</summary>
    public ExpectedMessages Press(int status, int note, ControllerEvent evt)
    {
        Presses.Add((status - NoteOn + 1, note), evt);
        return this;
    }

    /// <summary>A button that acts on both edges.</summary>
    public ExpectedMessages Hold(int status, int note, Func<bool, ControllerEvent> make)
    {
        Releases.Add((status - NoteOn + 1, note), make(false));
        return Press(status, note, make(true));
    }

    /// <summary>A row of pads: the event of each is the page's shared job, <see cref="PadJobs"/>.</summary>
    public ExpectedMessages Pads(int status, int firstNote, int count, int deck, PadPage page, bool shifted = false, PadJobOptions? jobs = null)
    {
        var padJobs = new PadJobs(jobs ?? new PadJobOptions());
        for (var pad = 0; pad < count; pad++)
        {
            var at = (status - NoteOn + 1, firstNote + pad);
            if (padJobs.Translate(deck, page, pad, shifted, isDown: true) is { } press) Presses.Add(at, press);
            if (padJobs.Translate(deck, page, pad, shifted, isDown: false) is { } release) Releases.Add(at, release);
            if (!shifted) PadLights.Add((deck, page, pad), [(byte)status, (byte)(firstNote + pad)]);
        }
        return this;
    }

    public ExpectedMessages Control(int status, int control, Func<int, ControllerEvent?> make)
    {
        Controls.Add((status - ControlChange + 1, control), make);
        return this;
    }

    public ExpectedMessages Light(int deck, LightFunction function, int status, int note)
    {
        Lights.Add((deck, function), [(byte)status, (byte)note]);
        return this;
    }

    public double Plain(int value) => value / 127.0;

    /// <summary>A control with a centre: 64 is exactly the middle.</summary>
    public double Centred(int value) => value <= 64 ? value / 128.0 : 0.5 + (value - 64) / 126.0;

    /// <summary>A wheel that sends 1 and up clockwise, 127 and down counter-clockwise.</summary>
    public ControllerEvent? Wheel(int deck, int value, int ticksPerStep, JogSource source) =>
        value == 0 ? null : new ControllerEvent.JogRotated(deck, (value < 64 ? value : value - 128) * ticksPerStep, source);
}
