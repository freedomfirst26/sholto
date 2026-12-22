using Microsoft.Extensions.Options;
using Sholto.App.Audio.TimeStretch;
using Sholto.TestSupport.Allocation;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.TimeStretch;

public class KeyLockStretcherTests
{
    private const int SampleRate = 48000;
    private const int CallFrames = 960;

    private readonly KeyLockOptions _options = new();
    private readonly TestSignals _signals = new();

    private IKeyLockStretcher NewStretcher() =>
        new KeyLockStretcherFactory(Options.Create(_options)).Create();

    [Theory]
    [InlineData(1.08f)]
    [InlineData(0.92f)]
    public void Pitch_stays_put_at_plus_and_minus_8_percent(float speed)
    {
        var source = new StereoBufferGrainSource(_signals.SineFrames(4 * SampleRate, 1000));
        var stretcher = NewStretcher();
        var output = new float[2 * SampleRate * 2];
        double position = 0;

        for (int offset = 0; offset < output.Length; offset += CallFrames * 2)
        {
            int written = stretcher.Render(source, output.AsSpan(offset, CallFrames * 2), ref position, speed, speed);
            Assert.Equal(CallFrames, written);
        }

        var secondHalf = _signals.Left(output, SampleRate, SampleRate);
        double hz = new PitchMeter().DominantHz(secondHalf, SampleRate, 800, 1300);
        Assert.True(Math.Abs(hz - 1000) <= 2, $"measured {hz} Hz at {speed}x");
    }

    [Fact]
    public void Position_advances_exactly_by_speed()
    {
        var source = new StereoBufferGrainSource(_signals.SineFrames(2 * SampleRate, 1000));
        var stretcher = NewStretcher();
        var output = new float[CallFrames * 2];
        double position = 0;

        for (int call = 0; call < SampleRate / CallFrames; call++)
            stretcher.Render(source, output, ref position, 1.08f, 1.08f);

        // The speed is a float, as the providers' is: 48000 steps of (double)1.08f.
        Assert.Equal(SampleRate * (double)1.08f, position, 1e-6);
        Assert.Equal(51840, position, 0.01);
    }

    [Fact]
    public void Ramped_speed_advances_by_the_ramp()
    {
        var source = new StereoBufferGrainSource(_signals.SineFrames(SampleRate, 1000));
        var stretcher = NewStretcher();
        double position = 0;

        stretcher.Render(source, new float[CallFrames * 2], ref position, 1.0f, 1.1f);

        double expected = 0;
        for (int i = 0; i < CallFrames; i++)
            expected += 1.0f + (1.1f - 1.0f) * ((i + 1) / (float)CallFrames);
        Assert.Equal(expected, position, 1e-6);
    }

    [Fact]
    public void Render_stops_at_the_end_of_the_source()
    {
        var source = new StereoBufferGrainSource(_signals.SineFrames(10000, 1000));
        var stretcher = NewStretcher();
        var output = new float[4096 * 2];
        double position = 9000;

        int written = stretcher.Render(source, output, ref position, 1.08f, 1.08f);

        Assert.InRange(written, 1, (int)Math.Ceiling((9999 - 9000) / 1.08));
        Assert.Equal(0, stretcher.Render(source, output, ref position, 1.08f, 1.08f));
    }

    [Fact]
    public void First_hop_after_reset_is_the_source_unwindowed()
    {
        var samples = _signals.NoiseFrames(SampleRate, 1234, 0.5f);
        var source = new StereoBufferGrainSource(samples);
        var stretcher = NewStretcher();
        var output = new float[CallFrames * 2];

        double elsewhere = 20000;
        for (int call = 0; call < 5; call++)
            stretcher.Render(source, output, ref elsewhere, 1.05f, 1.05f);

        stretcher.Reset();
        double position = 1000;
        stretcher.Render(source, output, ref position, 1.05f, 1.05f);

        int hop = _options.WindowFrames / 2;
        for (int s = 0; s < hop * 2; s++)
            Assert.Equal(samples[1000 * 2 + s], output[s]);
    }

    [Theory]
    [InlineData(1.08f)]
    [InlineData(0.92f)]
    public void Stretched_low_sine_has_no_clicks(float speed)
    {
        // A 100 Hz sine at 0.5 steps at most 0.0065 per frame; a badly aligned grain seam would jump far more.
        var source = new StereoBufferGrainSource(_signals.SineFrames(4 * SampleRate, 100));
        var stretcher = NewStretcher();
        var output = new float[2 * SampleRate * 2];
        double position = 0;
        for (int offset = 0; offset < output.Length; offset += CallFrames * 2)
            stretcher.Render(source, output.AsSpan(offset, CallFrames * 2), ref position, speed, speed);

        float maxStep = 0;
        for (int n = 1; n < output.Length / 2; n++)
            maxStep = Math.Max(maxStep, Math.Abs(output[2 * n] - output[2 * (n - 1)]));
        Assert.True(maxStep <= 0.05f, $"largest step {maxStep}");
    }

    [Fact]
    public void Render_allocates_nothing()
    {
        var source = new StereoBufferGrainSource(_signals.SineFrames(10 * SampleRate, 1000));
        var stretcher = NewStretcher();
        var output = new float[CallFrames * 2];
        double position = 0;
        stretcher.Render(source, output, ref position, 1.08f, 1.08f);

        var result = new AllocationWindows(50).Measure(() =>
            stretcher.Render(source, output, ref position, 1.08f, 1.08f));

        Assert.Equal(0, result.AllocatingWindows);
    }
}
