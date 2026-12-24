using System.Net.Sockets;
using System.Text;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Logging;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>The switch over a real socket, always in a temp folder.</summary>
public sealed class AssistantAccessSocketTests : IDisposable
{
    private const string ListLine = """{"v":1,"op":"list"}""" + "\n";
    private const string PlayLine = """{"v":1,"op":"call","name":"play","arguments":{"deck":2}}""" + "\n";

    // Short: a Unix socket path holds at most 108 bytes.
    private readonly string _folder = Directory.CreateTempSubdirectory("saa").FullName;

    private string SocketPath => Path.Combine(_folder, "r", "m.sock");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void A_saved_off_never_makes_the_socket()
    {
        using var app = new SocketApp(SocketPath, saved: "0");

        // Not even its folder, which is made just before listening.
        Assert.False(Directory.Exists(Path.GetDirectoryName(SocketPath)));
        Assert.DoesNotContain(app.Rig.Logs.Lines, line => line.Message.Contains("listening"));
    }

    [Fact]
    public async Task Off_closes_a_live_client_within_a_second_and_on_again_serves_at_the_same_path()
    {
        using var app = new SocketApp(SocketPath);
        using var idle = await ConnectAsync();

        app.Turn(false);

        await AssertClosedAsync(idle);
        Assert.False(File.Exists(SocketPath));
        await Assert.ThrowsAnyAsync<SocketException>(ConnectAsync);

        app.Turn(true);

        Assert.Contains("\"get_state\"", await AskAsync(ListLine));
    }

    [Fact]
    public async Task Off_in_the_middle_of_a_call_ends_it()
    {
        using var app = new SocketApp(SocketPath);
        var play = new SilentPlay();
        app.Register(play);
        app.Publish(new DeckContentChanged(
            1, new DeckTrack("/m/2.flac", "Track 2", "Artist", TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true, null));
        using var client = await ConnectAsync();
        await client.SendAsync(Encoding.UTF8.GetBytes(PlayLine), SocketFlags.None, Limit(10));
        await play.Received.Task.WaitAsync(Limit(10));

        app.Turn(false);

        await AssertClosedAsync(client);
        Assert.False(File.Exists(SocketPath));
        Assert.DoesNotContain(app.Rig.Logs.Lines, line => line.Level == LogLevel.Error);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(21)]
    public async Task Many_quick_flicks_leave_the_last_state_and_no_stray_file(int flicks)
    {
        using var app = new SocketApp(SocketPath);
        var on = true;

        for (var i = 0; i < flicks; i++) app.Turn(on = !on);

        Assert.Equal(on, app.Rig.State.On);
        Assert.Null(app.Rig.State.Problem);
        Assert.Equal(on ? [SocketPath] : [], Directory.GetFiles(Path.GetDirectoryName(SocketPath)!));
        if (on) Assert.Contains("\"get_state\"", await AskAsync(ListLine));
        Assert.DoesNotContain(app.Rig.Logs.Lines, line => line.Level is LogLevel.Error or LogLevel.Warn);
    }

    [Fact]
    public async Task A_second_sholto_says_so_leaves_the_socket_alone_and_connects_once_the_first_has_closed()
    {
        using var first = new SocketApp(SocketPath);
        using var second = new SocketApp(SocketPath);
        Assert.True(second.Rig.State.On);
        Assert.Contains("Another open Sholto", second.Rig.State.Problem);

        second.Turn(false);
        Assert.Contains("\"get_state\"", await AskAsync(ListLine));

        first.Turn(false);
        second.Turn(true);

        Assert.Null(second.Rig.State.Problem);
        Assert.Contains("\"get_state\"", await AskAsync(ListLine));
    }

    [Fact]
    public void Closing_the_app_removes_the_socket()
    {
        var app = new SocketApp(SocketPath);
        Assert.True(File.Exists(SocketPath));

        app.Dispose();

        Assert.False(File.Exists(SocketPath));
    }

    /// <summary>Closed within a second: an end, or a reset when the app had not picked the connection up yet.</summary>
    private async Task AssertClosedAsync(Socket client)
    {
        try
        {
            Assert.Equal(0, await client.ReceiveAsync(new byte[1], SocketFlags.None, Limit(1)));
        }
        catch (SocketException ex)
        {
            Assert.Equal(SocketError.ConnectionReset, ex.SocketErrorCode);
        }
    }

    private CancellationToken Limit(double seconds)
    {
        var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(seconds));
        return limit.Token;
    }

    private async Task<Socket> ConnectAsync()
    {
        var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await client.ConnectAsync(new UnixDomainSocketEndPoint(SocketPath), Limit(10));
        return client;
    }

    private async Task<string?> AskAsync(string line)
    {
        using var client = await ConnectAsync();
        await using var stream = new NetworkStream(client);
        await stream.WriteAsync(Encoding.UTF8.GetBytes(line), Limit(10));
        using var reader = new StreamReader(stream);
        return await reader.ReadLineAsync(Limit(10));
    }
}
