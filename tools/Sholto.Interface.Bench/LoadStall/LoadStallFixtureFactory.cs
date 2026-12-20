using Sholto.App.Analysis.Stems;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Generates the scenario's tracks with <see cref="ISyntheticTrackWriter"/>; files already there are kept.</summary>
public sealed class LoadStallFixtureFactory(ISyntheticTrackWriter writer) : ILoadStallFixtureFactory
{
    private readonly ISyntheticTrackWriter _writer = writer;

    /// <inheritdoc/>
    public LoadStallFixture Create(string directory, LoadStallOptions options)
    {
        Directory.CreateDirectory(directory);
        string Track(string name, double seconds, int seed)
        {
            var path = Path.Combine(directory, name);
            if (!File.Exists(path)) _writer.Write(path, seconds, seed);
            return path;
        }

        string Long(string name, int seed) => Track($"{name}-{options.TrackSeconds:F0}s.wav", options.TrackSeconds, seed);

        return new LoadStallFixture(
            Track($"playing-{options.PlayingTrackSeconds:F0}s.wav", options.PlayingTrackSeconds, 1),
            Long("loaded", 2),
            new StemPaths(Vocals: Long("vocals", 3), Drums: Long("drums", 4), Bass: Long("bass", 5), Other: Long("other", 6)));
    }
}
