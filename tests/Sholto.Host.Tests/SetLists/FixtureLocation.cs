using Sholto.App.Storage.Database;

namespace Sholto.Host.Tests.SetLists;

/// <summary>The library database at a path of the test's own.</summary>
internal sealed class FixtureLocation(string path) : ILibraryLocation
{
    private readonly string _path = path;

    public string DefaultDbPath() => _path;
}
