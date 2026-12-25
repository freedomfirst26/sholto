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
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Tests.Mixer;

/// <summary>MASTER CUE pressed while the output device is still being chosen: its light is on, so the audio engine must have it from
/// the moment there is one.</summary>
public class MasterCueBeforeAudioTests
{
    private readonly RecordingLogFactory _logs = new();
    private readonly MasterCueOutput _output = new(new EqualPowerCrossfade());

    private AudioEngine NewEngine() => new(
        [], new NoPipeWire(), new FakeControllerSoundCard("none"),
        new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions())), new NullMasterTap(),
        new AudioFormat { SampleRate = AudioFileDecoder.TargetSampleRate, Channels = AudioFileDecoder.TargetChannels, Format = SampleFormat.F32 },
        Options.Create(new AudioOutputOptions()), new SilentTimingReporter(), _logs.Create("AudioEngine"));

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
