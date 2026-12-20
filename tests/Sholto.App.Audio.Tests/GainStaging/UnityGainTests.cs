using Sholto.App.Audio.Tests.Recording;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;
using Xunit;

namespace Sholto.App.Audio.Tests.GainStaging;

/// <summary>A component set to unity gain passes what it generates through SoundFlow's Process bit for bit, on the stereo and
/// the multichannel (device) path alike: no pan stage left.</summary>
public class UnityGainTests
{
    private readonly MiniAudioEngine _engine = new();

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void Process_passes_the_generated_samples_through_exactly(int channels)
    {
        var format = new AudioFormat { SampleRate = 48000, Channels = channels, Format = SampleFormat.F32 };
        var source = new RampSource(_engine, format);
        var buffer = new float[64 * channels];
        source.Process(buffer, channels);
        for (int i = 0; i < buffer.Length; i++) Assert.Equal(i * 1e-5f, buffer[i]);
    }
}
