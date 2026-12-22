using Sholto.App.Analysis.Stems;

namespace Sholto.Interface.Bench.LoadStall;

/// <inheritdoc cref="ILoadStallFixtureFactory"/>
public sealed class LoadStallFixtureFactory : ILoadStallFixtureFactory
{
    /// <inheritdoc/>
    public LoadStallFixture Create(string directory, LoadStallOptions options)
    {
        string Long(string name) => Path.Combine(directory, $"{name}-{options.TrackSeconds:F0}s.wav");

        return new LoadStallFixture(
            Path.Combine(directory, $"playing-{options.PlayingTrackSeconds:F0}s.wav"),
            Long("loaded"),
            new StemPaths(Vocals: Long("vocals"), Drums: Long("drums"), Bass: Long("bass"), Other: Long("other")));
    }
}
