using Sholto.App.Analysis.Stems;

namespace Sholto.Interface.Bench.LoadStall;

/// <inheritdoc cref="ILoadStallFixtureFactory"/>
public sealed class LoadStallFixtureFactory : ILoadStallFixtureFactory
{
    // Generated files are kept between runs; raise this when what SyntheticTrackWriter writes changes.
    private const int FixtureVersion = 2;

    /// <inheritdoc/>
    public LoadStallFixture Create(string directory, LoadStallOptions options)
    {
        string Long(string name) => Path.Combine(directory, $"{name}-v{FixtureVersion}-{options.TrackSeconds:F0}s.wav");

        return new LoadStallFixture(
            Path.Combine(directory, $"playing-{options.PlayingTrackSeconds:F0}s.wav"),
            Long("loaded"),
            new StemPaths(Vocals: Long("vocals"), Drums: Long("drums"), Bass: Long("bass"), Other: Long("other")));
    }
}
