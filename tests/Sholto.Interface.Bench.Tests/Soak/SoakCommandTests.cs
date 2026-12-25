using Sholto.Interface.Bench.Soak;

namespace Sholto.Interface.Bench.Tests.Soak;

/// <summary><c>soak</c> as it is composed. No sound device is opened.</summary>
[Collection(SoakCollection.Name)]
public sealed class SoakCommandTests
{
    private readonly StringWriter _output = new();
    private readonly ISoakCommand _command;

    public SoakCommandTests() => _command = new SoakCommandFactory(new RecordingLogFactory()).Create(_output);

    // Three loads, each a control and a loaded run of 20 seconds.
    [Fact]
    [Trait("Category", "Timing")]
    public void TwoMinutes_OfEveryLoad_OnTheCSharpEngine_HaveNoFaultAndNoRefusedOrder()
    {
        int exit = _command.Run(["--engine", "managed", "--decks", "4", "--minutes", "2", "--load", "all"]);

        Assert.True(exit == 0, _output.ToString());
        Assert.Contains("No sound card is involved", _output.ToString());
        Assert.Contains("[Track control, end]", _output.ToString());
        Assert.Contains("[Track, end]", _output.ToString());
    }

    [Fact]
    [Trait("Category", "Timing")]
    public void TwoMinutes_OfEveryLoad_OnTheRustEngine_HaveNoFaultNoDroppedOrderAndNoLongGap()
    {
        new NativeLibraryGate().SkipWithoutIt();

        int exit = _command.Run(["--engine", "native", "--decks", "4", "--minutes", "2", "--load", "all"]);

        Assert.True(exit == 0, _output.ToString());
        Assert.Contains("[Track control, end]", _output.ToString());
        Assert.Contains("[Track, end]", _output.ToString());
    }

    [Fact]
    public void AnEngineThatIsNotThere_IsReported_AndNothingRuns()
    {
        Assert.Equal(1, _command.Run(["--engine", "absent"]));

        Assert.Contains("not available", _output.ToString());
        Assert.DoesNotContain("callbacks", _output.ToString());
    }

    [Theory]
    [InlineData("--load", "light")]
    [InlineData("--decks", "0")]
    [InlineData("--minutes", "-1")]
    [InlineData("--speed", "1")]
    public void ABadOption_IsRefused(string name, string value)
    {
        Assert.Equal(1, _command.Run([name, value]));

        Assert.Contains("error:", _output.ToString());
    }
}
