using Sholto.App.Analysis.Stems;

namespace Sholto.Interface.Bench.LoadStall;

/// <inheritdoc cref="ILoadStallFixtureFactory"/>
public sealed class LoadStallFixtureFactory : ILoadStallFixtureFactory
{
    /// <inheritdoc/>
    public LoadStallFixture Create(string directory, LoadStallOptions options)
    {
        return new LoadStallFixture(
            Path.Combine(directory, $"playing-{options.PlayingTrackSeconds:F0}s.wav"),
            Path.Combine(directory, $"mix-{options.TrackSeconds:F0}s.wav"),
            new StemPaths(Path.Combine(directory, $"stems-{options.TrackSeconds:F0}s")));
    }
}
