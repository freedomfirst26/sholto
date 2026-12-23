using Sholto.Host.Configuration;

namespace Sholto.Host.Tests.Configuration;

public class AudioTimingOptionsFactoryTests
{
    private static bool Enabled(string? value) =>
        new EnvironmentOptionsFactory(name => name == "SHOLTO_AUDIO_TIMING" ? value : null).AudioTiming().Enabled;

    [Fact]
    public void Zero_turns_timing_off() => Assert.False(Enabled("0"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("true")]
    public void Absent_or_any_other_value_leaves_timing_on(string? value) => Assert.True(Enabled(value));
}
