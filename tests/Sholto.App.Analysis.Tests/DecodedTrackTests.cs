namespace Sholto.App.Analysis.Tests;

public class DecodedTrackTests
{
    [Fact]
    public void Lazy_samples_are_made_once_and_only_when_asked()
    {
        int made = 0;
        var track = new DecodedTrack("a.wav", () => { made++; return new float[] { 1, 2 }; }, 48000, 2);

        Assert.Equal(0, made);
        Assert.Equal(2, track.StereoSamples.Length);
        Assert.Same(track.StereoSamples, track.StereoSamples);
        Assert.Equal(1, made);
    }
}
