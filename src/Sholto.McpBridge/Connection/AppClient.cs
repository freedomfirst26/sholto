using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Sholto.McpBridge.Serving;

namespace Sholto.McpBridge.Connection;

/// <summary>Speaks the app's wire protocol: one connection per request, one JSON line each way.</summary>
public sealed class AppClient(ISocketLocation location, BridgeOptions options) : IAppClient
{
    private const int ProtocolVersion = 1;
    private const string NoAnswer = "Sholto did not answer in time";
    private const string Closed =
        "Sholto closed the connection without a reply: it was closed, or its AI assistant switch was turned off";
    private const string NotValid = "Sholto sent a reply that is not valid";

    private readonly ISocketLocation _location = location;
    private readonly BridgeOptions _options = options;

    public Task<AppReply> ListAsync(CancellationToken cancel) => AskAsync(Request("list", null, null), cancel);

    public Task<AppReply> CallAsync(string name, string argumentsJson, CancellationToken cancel) =>
        AskAsync(Request("call", name, argumentsJson), cancel);

    private async Task<AppReply> AskAsync(byte[] request, CancellationToken cancel)
    {
        using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        if (!await ConnectAsync(socket, cancel).ConfigureAwait(false))
            return new AppReply(false, null, false, null, null);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.ReplyTimeoutSeconds));
        try
        {
            await using var stream = new NetworkStream(socket);
            await stream.WriteAsync(request, timeout.Token).ConfigureAwait(false);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var line = await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false);
            return line is null ? Failed(Closed) : Read(line);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            return Failed(NoAnswer);
        }
        catch (Exception e) when (e is IOException or SocketException)
        {
            return Failed(Closed);
        }
    }

    private async Task<bool> ConnectAsync(Socket socket, CancellationToken cancel)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.ConnectTimeoutSeconds));
        try
        {
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(_location.Path), timeout.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception e) when (e is SocketException or ArgumentException) // ArgumentException: a path too long for a socket
        {
            return false;
        }
    }

    // Arguments are parsed and rewritten, so white space in them cannot break the one-line protocol.
    private byte[] Request(string op, string? name, string? argumentsJson)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteNumber("v", ProtocolVersion);
            writer.WriteString("op", op);
            if (name is not null)
                writer.WriteString("name", name);
            if (argumentsJson is not null)
            {
                using var arguments = JsonDocument.Parse(argumentsJson);
                writer.WritePropertyName("arguments");
                arguments.RootElement.WriteTo(writer);
            }

            writer.WriteEndObject();
        }

        buffer.WriteByte((byte)'\n');
        return buffer.ToArray();
    }

    private AppReply Read(string line)
    {
        try
        {
            using var json = JsonDocument.Parse(line);
            var root = json.RootElement;
            if (root.GetProperty("v").GetInt32() != ProtocolVersion)
                return Failed(NotValid);
            if (!root.GetProperty("ok").GetBoolean())
                return Failed(root.GetProperty("error").GetString() ?? NotValid);
            if (root.TryGetProperty("tools", out var tools))
                return new AppReply(true, [.. tools.EnumerateArray().Select(ReadTool)], false, null, null);
            return new AppReply(true, null, root.GetProperty("isError").GetBoolean(), root.GetProperty("result").GetRawText(), null);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            return Failed(NotValid);
        }
    }

    private AppTool ReadTool(JsonElement tool) => new(
        tool.GetProperty("name").GetString() ?? "",
        tool.GetProperty("description").GetString() ?? "",
        tool.GetProperty("inputSchema").GetRawText(),
        tool.GetProperty("readOnly").GetBoolean(),
        tool.GetProperty("destructive").GetBoolean());

    private AppReply Failed(string failure) => new(true, null, false, null, failure);
}
