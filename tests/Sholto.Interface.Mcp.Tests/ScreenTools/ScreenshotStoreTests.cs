using Microsoft.Extensions.Options;
using Sholto.Interface.Mcp.ScreenTools;

namespace Sholto.Interface.Mcp.Tests.ScreenTools;

/// <summary>Screenshots on disk: private, beside the socket, and only the newest kept.</summary>
public sealed class ScreenshotStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "smcp-shots-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly FixedTime _time = new();
    private readonly ScreenshotStore _store;

    public ScreenshotStoreTests() => _store = new ScreenshotStore(
        Options.Create(new McpOptions { SocketPath = Path.Combine(_root, "m.sock"), ScreenshotsKept = 3 }), _time);

    private string Folder => Path.Combine(_root, "screenshots");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void It_writes_the_picture_beside_the_socket_for_this_user_only()
    {
        var path = _store.Save(new byte[] { 1, 2, 3 });

        Assert.Equal(Folder, Path.GetDirectoryName(path));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(path));
        if (OperatingSystem.IsWindows()) return;
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(Folder));
    }

    [Fact]
    public void Only_the_newest_are_kept_and_other_files_are_left_alone()
    {
        Directory.CreateDirectory(Folder);
        var other = Path.Combine(Folder, "holiday.png");
        File.WriteAllText(other, "mine");

        var saved = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            saved.Add(_store.Save(new byte[] { 1 }));
            _time.Now += TimeSpan.FromSeconds(1);
        }

        Assert.Equal([other, .. saved[2..]], Directory.GetFiles(Folder).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Two_in_the_same_instant_get_a_file_each() =>
        Assert.NotEqual(_store.Save(new byte[] { 1 }), _store.Save(new byte[] { 2 }));

    [Fact]
    public void The_new_one_stays_when_the_clock_was_set_back()
    {
        for (var i = 0; i < 3; i++) _store.Save(new byte[] { 1 });
        _time.Now -= TimeSpan.FromDays(1);

        var newest = _store.Save(new byte[] { 2 });

        Assert.True(File.Exists(newest));
        Assert.Equal(3, Directory.GetFiles(Folder).Length);
    }
}
