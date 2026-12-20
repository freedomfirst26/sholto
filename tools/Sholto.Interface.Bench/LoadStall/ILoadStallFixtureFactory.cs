namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Writes the load-stall scenario's generated tracks.</summary>
public interface ILoadStallFixtureFactory
{
    /// <summary>Writes the playing track, the loaded track and its four stems into <paramref name="directory"/>.</summary>
    LoadStallFixture Create(string directory, LoadStallOptions options);
}
