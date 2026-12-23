using Sholto.App.Analysis.Harmony;
using Sholto.App.Storage.Backup;
using Sholto.App.Storage.Database;

namespace Sholto.App.Storage.Tests;

/// <summary>Pins the default library database path.</summary>
public class SholtoStorageDefaultPathTests
{
    private static SholtoStorage NewStorage() => new(
        new DatabaseStackFactory(new KeyFactory(), new RecordingLogFactory()),
        new SholtoDbContextOptionsFactory(),
        new LibraryBackup(),
        new LibraryLocation(),
        new RecordingLogFactory());

    [Fact]
    public void DefaultDbPath_is_local_share()
    {
        var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "sholto", "library.db");

        Assert.Equal(expected, NewStorage().DefaultDbPath());
    }
}
