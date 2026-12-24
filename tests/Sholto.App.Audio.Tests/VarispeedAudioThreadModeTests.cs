using Microsoft.Extensions.Options;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.Tests.Signals;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio.Tests;

/// <summary>v1.5.0 closed on the first pause of a sped-up deck: on an AVX-512 processor, with denormals treated as zero as
/// on the live audio thread, the table positions came out as int.MinValue. The read must sound the same in that mode.
/// On a processor without AVX-512 this passes either way.</summary>
public class VarispeedAudioThreadModeTests
{
    private const int Frames = 48000;
    private const int TrackFrames = 200_000;

    private readonly TestSignals _signals = new();
    private readonly DenormalsAsZeroThread _audioThread = new();
    private readonly IOptions<VarispeedOptions> _options = Options.Create(new VarispeedOptions());

    private float[] Read(float from, float to)
    {
        var reader = new PolyphaseSincReader(new SincKernel(_options), _options);
        var source = new StereoBufferGrainSource(_signals.NoiseFrames(TrackFrames, 21, 0.5f));
        var output = new float[Frames * 2];
        double at = 5000;
        Assert.Equal(Frames, reader.Read(source, output, Frames, from, to, 0, Frames, ref at, TrackFrames - 2, TrackFrames - 2));
        return output;
    }

    [Theory]
    [InlineData(1.024f, 1.024f)]
    [InlineData(1.06f, 0f)]       // the brake of a pause
    [InlineData(1f, 3f)]
    [InlineData(0.9f, 0.9f)]
    public void The_read_sounds_the_same_on_the_audio_thread(float from, float to)
    {
        Assert.SkipUnless(_audioThread.IsSupported, "needs 64-bit x86 Linux");
        var expected = Read(from, to);
        float[] actual = [];

        _audioThread.Run(() => actual = Read(from, to));

        Assert.Contains(expected, s => Math.Abs(s) > 0.05f);
        for (int i = 0; i < expected.Length; i++) Assert.Equal(expected[i], actual[i], 1e-5f);
    }
}
