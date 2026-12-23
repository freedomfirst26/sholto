using System.Net.Sockets;
using Microsoft.Extensions.Options;
using Sholto.Data.Logging;
using Sholto.Interface.Mcp.Dispatch;
using Sholto.Interface.Mcp.Tooling;
using Sholto.Interface.Mcp.Wire;

namespace Sholto.Interface.Mcp.Endpoint;

/// <summary>Listens on the per-user Unix socket and answers one request per connection. Everything after
/// <see cref="Start"/> runs on the thread pool. Failing to listen is logged, never thrown: the app runs on without MCP.</summary>
public sealed class SocketEndpoint(IToolCatalog catalog, IToolRunner runner, IWireCodec codec,
    IOptions<McpOptions> options, ILog log) : IMcpEndpoint
{
    private const string CouldNotOpen = "The connection could not be opened. Sholto's log says why.";
    private const string AnotherSholto = "Another open Sholto has the connection. Close it, then turn this off and on again.";
    private const int Backlog = 8;
    private const int ProbeMilliseconds = 250;
    private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode PrivateFolder = PrivateFile | UnixFileMode.UserExecute;

    private readonly IToolCatalog _catalog = catalog;
    private readonly IToolRunner _runner = runner;
    private readonly IWireCodec _codec = codec;
    private readonly McpOptions _options = options.Value;
    private readonly ILog _log = log;
    private readonly RequestLineReader _lines = new(options.Value.MaxRequestBytes);
    private readonly CancellationTokenSource _stop = new();
    private Socket? _listener;
    private bool _disposed;

    public string? Start()
    {
        if (string.IsNullOrEmpty(_options.SocketPath))
        {
            _log.Warn("MCP socket path is empty; not listening");
            return CouldNotOpen;
        }

        try
        {
            return Listen(_options.SocketPath);
        }
        catch (Exception ex)
        {
            CloseListener();
            _log.Error($"could not listen on {_options.SocketPath}; MCP is off: {ex.Message}");
            return CouldNotOpen;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _stop.Cancel();
        CloseListener();
        _stop.Dispose();
    }

    /// <summary>Why it does not listen, or null.</summary>
    private string? Listen(string path)
    {
        // A socket has no length, so this is some other file, there because of a mistyped SHOLTO_MCP_SOCKET.
        if (File.Exists(path) && new FileInfo(path).Length > 0)
        {
            _log.Error($"{path} is a file and not a socket; it is left alone and MCP is off");
            return $"There is already a file at {path}, and it is not Sholto's.";
        }

        MakePrivateFolder(Path.GetDirectoryName(Path.GetFullPath(path))!);
        if (File.Exists(path))
        {
            if (IsAnswered(path))
            {
                _log.Warn($"another Sholto is already listening on {path}; MCP is off in this instance");
                return AnotherSholto;
            }

            File.Delete(path);
        }

        var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            listener.Bind(new UnixDomainSocketEndPoint(path));
        }
        catch
        {
            listener.Dispose();
            throw;
        }

        // From here the socket file is this instance's to delete.
        _listener = listener;
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, PrivateFile);
        listener.Listen(Backlog);
        _log.Info($"listening on {path}");

        // On the pool, so that nothing resumes on the app thread Start was called on.
        var stop = _stop.Token;
        _ = Task.Run(() => AcceptLoopAsync(listener, stop));
        return null;
    }

    private void MakePrivateFolder(string folder)
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(folder);
            return;
        }

        Directory.CreateDirectory(folder, PrivateFolder);
        File.SetUnixFileMode(folder, PrivateFolder);
    }

    /// <summary>Whether a live process owns the socket file. Only an outright refusal means nobody does: a listener too
    /// busy to answer in time is still alive, and its socket must not be taken.</summary>
    private bool IsAnswered(string path)
    {
        using var probe = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        using var limit = new CancellationTokenSource(ProbeMilliseconds);
        try
        {
            probe.ConnectAsync(new UnixDomainSocketEndPoint(path), limit.Token).AsTask().GetAwaiter().GetResult();
            return true;
        }
        catch (SocketException ex) when (ex.SocketErrorCode is SocketError.ConnectionRefused or SocketError.AddressNotAvailable)
        {
            return false;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException)
        {
            return true;
        }
    }

    private void CloseListener()
    {
        if (_listener is not { } listener)
            return;
        _listener = null;
        try
        {
            // Before the close: once it is closed, another Sholto may have put its own socket here.
            File.Delete(_options.SocketPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warn($"could not delete {_options.SocketPath}: {ex.Message}");
        }

        listener.Dispose();
    }

    private async Task AcceptLoopAsync(Socket listener, CancellationToken stop)
    {
        try
        {
            while (true)
            {
                var client = await listener.AcceptAsync(stop);
                _ = ServeAsync(client, stop);
            }
        }
        catch (Exception) when (stop.IsCancellationRequested)
        {
            // Dispose.
        }
        catch (Exception ex)
        {
            // Closed, so that clients are refused at once instead of waiting on a socket nobody serves.
            listener.Dispose();
            _log.Error($"stopped listening on {_options.SocketPath}: {ex.Message}");
        }
    }

    private async Task ServeAsync(Socket client, CancellationToken stop)
    {
        try
        {
            using (client)
                await ExchangeAsync(client, stop);
        }
        catch (OperationCanceledException)
        {
            // The client was silent for too long, or the endpoint stopped.
        }
        catch (SocketException ex)
        {
            _log.Write(LogLevel.Debug, $"client left: {ex.Message}");
        }
        catch (Exception ex)
        {
            _log.Error($"connection failed: {ex.Message}");
        }
    }

    private async Task ExchangeAsync(Socket client, CancellationToken stop)
    {
        var patience = TimeSpan.FromSeconds(_options.ReadTimeoutSeconds);
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(stop);
        reading.CancelAfter(patience);
        var line = await _lines.ReadAsync(client, reading.Token);
        if (line is { Bytes: null, TooLong: false })
            return;

        var reply = line.Bytes is { } bytes
            ? await AnswerAsync(bytes, stop)
            : Failure($"request is larger than {_options.MaxRequestBytes} bytes");

        // A client that never reads its reply is given up on as well.
        using var writing = CancellationTokenSource.CreateLinkedTokenSource(stop);
        writing.CancelAfter(patience);
        await SendAsync(client, reply, writing.Token);
        client.Shutdown(SocketShutdown.Send);
        if (line.TooLong)
            await _lines.DiscardAsync(client, writing.Token);
    }

    private async Task<byte[]> AnswerAsync(byte[] line, CancellationToken stop)
    {
        try
        {
            var request = _codec.Decode(line);
            if (request.Op == "list")
                return _codec.Encode(new WireReply(_catalog.Descriptors, null, null));

            var result = await _runner.RunAsync(request.Name, request.Arguments, stop).WaitAsync(stop);
            return _codec.Encode(new WireReply(null, result, null));
        }
        catch (WireFormatException ex)
        {
            return Failure(ex.Message);
        }
        catch (Exception ex) when (!stop.IsCancellationRequested)
        {
            _log.Error($"request failed: {ex.Message}");
            return Failure($"Sholto could not answer: {ex.Message}");
        }
    }

    private byte[] Failure(string message) => _codec.Encode(new WireReply(null, null, message));

    private async Task SendAsync(Socket client, ReadOnlyMemory<byte> reply, CancellationToken cancel)
    {
        while (!reply.IsEmpty)
            reply = reply[await client.SendAsync(reply, SocketFlags.None, cancel)..];
    }
}
