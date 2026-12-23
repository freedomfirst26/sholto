namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Names the load-stall scenario's generated tracks.</summary>
public interface ILoadStallFixtureFactory
{
    /// <summary>The paths of the playing track, the loaded track and its four stems in <paramref name="directory"/>.</summary>
    LoadStallFixture Create(string directory, LoadStallOptions options);
}
