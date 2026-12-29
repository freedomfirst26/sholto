using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Timing;
using Sholto.App.Dsp;
using Sholto.App.Mixer;
using Sholto.App.Tests.Lifecycle;

using Sholto.App.Audio.Native;
using Sholto.Data.Messaging;
using Sholto.TestSupport.Decks;
using Sholto.TestSupport.Diagnostics;

namespace Sholto.App.Tests.Mixer;

/// <summary>MASTER CUE pressed while the output device is still being chosen: its light is on, so the audio engine must have it from
/// the moment there is one.</summary>
public class MasterCueBeforeAudioTests
{
    private readonly RecordingLogFactory _logs = new();
    private readonly MasterCueOutput _output = new(new EqualPowerCrossfade());

    private NativeAudioEngine NewEngine() => new(
        new OfflineEngine().Session, [], new NoPipeWire(), new FakeControllerSoundCard("none"),
        Options.Create(new AudioOutputOptions()), Options.Create(new AudioTimingOptions()), new SilentTimingReporter(),
        new DataBus(new ThrowingFailureSink()), _logs.Create("AudioEngine"));

    private int TimesSwitchedOn => _logs.Lines.Count(e => e.Message.Contains("master cue ON", StringComparison.Ordinal));

    [Fact]
    public void Switched_on_before_the_engine_exists_it_is_handed_over()
    {
        _output.SetMasterCue(true);

        _output.Attach(NewEngine());

        Assert.Equal(1, TimesSwitchedOn);
    }

    [Fact]
    public void Switched_on_and_off_again_nothing_is_handed_over()
    {
        _output.SetMasterCue(true);
        _output.SetMasterCue(false);

        _output.Attach(NewEngine());

        Assert.Equal(0, TimesSwitchedOn);
    }
}
