using Sholto.TestSupport.Decks;


namespace Sholto.App.Audio.Tests.TimeStretch;

public class PitchMeterTests
{
    private const int SampleRate = 48000;

    [Theory]
    [InlineData(1000.0)]
    [InlineData(1080.0)]
    public void Finds_a_1000_Hz_sine_within_a_tenth_of_a_hertz(double hz)
    {
        var mono = new float[SampleRate];
        for (int n = 0; n < mono.Length; n++)
            mono[n] = (float)(0.5 * Math.Sin(2 * Math.PI * hz * n / SampleRate));

        double found = new PitchMeter().DominantHz(mono, SampleRate, 800, 1300);

        Assert.True(Math.Abs(found - hz) < 0.1, $"found {found} Hz for {hz} Hz");
    }
}
