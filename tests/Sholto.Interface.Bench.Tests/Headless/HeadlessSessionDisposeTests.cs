using System.Text.Json;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Scenario;

namespace Sholto.Interface.Bench.Tests.Headless;

/// <summary>A <see cref="HeadlessSession"/> owns its decks: disposing it unloads both.</summary>
public sealed class HeadlessSessionDisposeTests : IDisposable
{
    private readonly string _wav = Path.Combine(Path.GetTempPath(), $"dispose-{Guid.NewGuid():N}.wav");

    public HeadlessSessionDisposeTests() => new ToneFixture(440, 2).WriteWav(_wav);

    public void Dispose() => File.Delete(_wav);

    private IHeadlessHostFactory NewFactory() => new HeadlessTestHostFactory().Create();

    private HeadlessSession RunLoadScenario() =>
        NewFactory().Create().RunScenario(new ScenarioFactory().Create(
            "{ \"actions\": [ { \"action\": \"load\", \"deck\": 1, \"track\": " + JsonSerializer.Serialize(_wav) + ", \"value\": 1.0 }, " +
            "{ \"action\": \"wait\", \"seconds\": 0.2 } ] }"));

    [Fact]
    public void Undisposed_session_keeps_the_track_on_its_deck()
    {
        using var session = RunLoadScenario();

        Assert.True(session.Deck1.IsLoaded);
    }

    [Fact]
    public void Dispose_unloads_the_track()
    {
        var session = RunLoadScenario();

        session.Dispose();

        Assert.False(session.Deck1.IsLoaded);
    }

    [Fact]
    public void A_second_dispose_is_harmless()
    {
        var session = RunLoadScenario();

        session.Dispose();
        session.Dispose();

        Assert.False(session.Deck1.IsLoaded);
    }
}
