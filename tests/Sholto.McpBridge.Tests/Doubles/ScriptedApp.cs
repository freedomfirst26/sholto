using System.Net.Sockets;
using System.Text;

namespace Sholto.McpBridge.Tests.Doubles;

/// <summary>A one-connection stand-in for Sholto's socket: reads one line, writes the scripted line (nothing when null)
/// and keeps the connection open until disposed.</summary>
internal sealed class ScriptedApp : IDisposable
{
    private readonly Socket _listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    private readonly CancellationTokenSource _closing = new();

    public ScriptedApp(string path, string? reply)
    {
        _listener.Bind(new UnixDomainSocketEndPoint(path));
        _listener.Listen();
        Received = ServeAsync(reply);
    }

    /// <summary>The request line, without its line end.</summary>
    public Task<string?> Received { get; }

    public void Dispose()
    {
        _closing.Cancel();
        _listener.Dispose();
    }

    private async Task<string?> ServeAsync(string? reply)
    {
        var socket = await _listener.AcceptAsync(_closing.Token);
        _closing.Token.Register(socket.Dispose);
        var stream = new NetworkStream(socket);
        var line = await new StreamReader(stream, Encoding.UTF8).ReadLineAsync(_closing.Token);
        if (reply is not null)
            await stream.WriteAsync(Encoding.UTF8.GetBytes(reply + "\n"), _closing.Token);
        return line;
    }
}
