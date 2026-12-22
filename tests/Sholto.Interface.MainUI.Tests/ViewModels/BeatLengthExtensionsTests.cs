using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.ViewModels;

public class BeatLengthExtensionsTests
{
    [Theory]
    [InlineData(0.0625, "1/16")]
    [InlineData(0.125, "1/8")]
    [InlineData(0.5, "1/2")]
    [InlineData(1, "1")]
    [InlineData(4, "4")]
    [InlineData(32, "32")]
    public void ToBeatLabel_reads_fractions_as_one_over_n_and_the_rest_as_the_number(double beats, string label) =>
        Assert.Equal(label, beats.ToBeatLabel());

    [Theory]
    [InlineData(0.5, "1/2")]
    [InlineData(1, "1 beat")]
    [InlineData(4, "4 beats")]
    public void ToBeatPhrase_adds_the_unit_to_whole_lengths(double beats, string phrase) =>
        Assert.Equal(phrase, beats.ToBeatPhrase());
}
