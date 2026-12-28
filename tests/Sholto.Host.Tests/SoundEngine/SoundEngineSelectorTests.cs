using Sholto.App.Audio.Output;
using Sholto.Host.Configuration;
using Sholto.Host.Crash;
using Sholto.Host.SoundEngine;

namespace Sholto.Host.Tests.SoundEngine;

/// <summary>Which engine a start uses: off unless saved, the variable over the saved choice, and the C# one once after a
/// bad end on the Rust one.</summary>
public sealed class SoundEngineSelectorTests
{
    private readonly LastRun _fine = new(false, []);

    private AudioEngineOptions Variable(string? value) =>
        new EnvironmentOptionsFactory(name => name == "SHOLTO_AUDIO_ENGINE" ? value : null).AudioEngine();

    [Theory]
    [InlineData(null, false)]
    [InlineData("0", false)]
    [InlineData("1", true)]
    public void The_saved_choice_decides_and_is_off_by_default(string? saved, bool rust)
    {
        var marker = new FakeRunMarker(false);

        var start = new SoundEngineSelector(marker).Select(Variable(null), saved, _fine);

        Assert.Equal(new SoundEngineStart(rust, rust, false, false), start);
        Assert.Equal(rust, marker.IsSet);
    }

    [Theory]
    [InlineData("native", "0", true)]
    [InlineData("managed", "1", false)]
    public void The_variable_wins_over_the_saved_choice(string variable, string saved, bool rust)
    {
        var start = new SoundEngineSelector(new FakeRunMarker(false)).Select(Variable(variable), saved, _fine);

        Assert.True(start.SetByVariable);
        Assert.Equal(rust, start.UseRust);
        Assert.Equal(saved == "1", start.Chosen);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void A_bad_end_on_the_rust_engine_is_fallen_back_from_once(bool crashed, bool unclean)
    {
        var selector = new SoundEngineSelector(new FakeRunMarker(true));

        var first = selector.Select(Variable(null), "1", new LastRun(crashed, [], unclean));
        var second = selector.Select(Variable(null), "1", _fine);

        Assert.Equal(new SoundEngineStart(true, false, false, true), first);
        Assert.Equal(new SoundEngineStart(true, true, false, false), second);
    }

    [Fact]
    public void A_crash_on_the_usual_engine_changes_nothing()
    {
        var start = new SoundEngineSelector(new FakeRunMarker(false))
            .Select(Variable(null), "1", new LastRun(true, [], true));

        Assert.True(start.UseRust);
        Assert.False(start.SkippedAfterCrash);
    }

    [Fact]
    public void The_variable_is_not_fallen_back_from()
    {
        var start = new SoundEngineSelector(new FakeRunMarker(true))
            .Select(Variable("native"), null, new LastRun(true, [], true));

        Assert.True(start.UseRust);
        Assert.False(start.SkippedAfterCrash);
    }
}
