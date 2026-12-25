using System.Text.Json.Nodes;
using Sholto.App.Audio.Mixing;
using SoundFlow.Backends.MiniAudio;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class RouterVectors(VectorSignals signals, RouterFixtureFactory routers, GainStagingOptions staging) : IVectorUnit
{
    private const int Frames = 12_000;

    private readonly VectorSignals _signals = signals;
    private readonly RouterFixtureFactory _routers = routers;
    private readonly GainStagingOptions _staging = staging;

    public string Name => "router";

    public void Export(VectorUnitWriter writer)
    {
        // Hot enough that two decks together drive the limiters.
        float[][] decks = [.. Enumerable.Range(0, 4).Select(d => _signals.Stereo(Frames, 50 + d, d < 2 ? 1.3f : 0.5f))];
        string[] files = [.. decks.Select((s, i) => writer.Signal($"deck{i}", s))];
        using var engine = new MiniAudioEngine();

        VectorRouter Open(string name, int channels, int count)
        {
            var format = _routers.Format(2);
            VectorMixSource[] sources =
                [.. decks.Take(count).Select(s => new VectorMixSource(new SignalComponent(engine, format, s)))];
            var one = writer.Case(name, new JsonObject
            {
                ["channels"] = channels,
                ["decks"] = new JsonArray([.. files.Take(count).Select(f => (JsonNode)f)]),
                ["headroomDb"] = writer.Numbers.Of(_staging.HeadroomDb),
                ["limiterCeilingDb"] = writer.Numbers.Of(_staging.LimiterCeilingDb),
                ["limiterLookaheadMs"] = writer.Numbers.Of(_staging.LimiterLookaheadMs),
                ["limiterReleaseMs"] = writer.Numbers.Of(_staging.LimiterReleaseMs),
                ["masterCue"] = false,
            });
            return new VectorRouter(one, writer.Numbers, _routers.Create(engine, channels, sources), sources, channels);
        }

        foreach (int channels in (int[])[2, 4])
        {
            var mix = Open($"mix-{channels}", channels, 2);
            mix.Deck(0, 1f, false);
            mix.Deck(1, 0f, false);
            mix.Render(960);
            mix.Deck(1, 1f, true);
            mix.Render(960);
            mix.Deck(0, 0.3f, true);
            mix.Deck(1, 0.7f, false);
            mix.Render(333);
            mix.MasterCue(true);
            mix.Render(960);
            mix.HeadphoneMix(1f, 0f);
            mix.Render(960);
            mix.HeadphoneMix(0f, 1f);
            mix.Render(960);
            mix.HeadphoneMix(0.6f, 0.4f);
            mix.Render(960);
            mix.HeadphoneMix(null, null);
            mix.Render(1);
            mix.Deck(0, 0f, false);
            mix.Deck(1, 0f, false);
            mix.MasterCue(false);
            mix.Render(960);

            var four = Open($"four-decks-{channels}", channels, 4);
            for (int d = 0; d < 4; d++) four.Deck(d, 1f, d % 2 == 0);
            four.Render(960);
            // More than the router's scratch holds (100 ms).
            four.Render(6000);
            four.Render(480);
        }
    }
}
