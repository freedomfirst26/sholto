using System.Net.Sockets;

namespace Sholto.Interface.Mcp.Endpoint;

/// <summary>Reads one newline-ended request from a client, never holding much more than the limit.</summary>
public sealed class RequestLineReader(int maxBytes)
{
    private const int ChunkBytes = 4096;
    private const byte NewLine = (byte)'\n';

    private readonly int _maxBytes = maxBytes;

    public async Task<RequestLine> ReadAsync(Socket client, CancellationToken cancel)
    {
        using var line = new MemoryStream();
        var chunk = new byte[ChunkBytes];
        while (true)
        {
            var read = await client.ReceiveAsync(chunk, SocketFlags.None, cancel);
            if (read == 0)
                return new RequestLine(null, TooLong: false);

            var end = Array.IndexOf(chunk, NewLine, 0, read);
            line.Write(chunk, 0, end < 0 ? read : end);
            if (line.Length > _maxBytes)
                return new RequestLine(null, TooLong: true);
            if (end >= 0)
                return new RequestLine(line.ToArray(), TooLong: false);
        }
    }

    /// <summary>Throws away what the client still sends until it closes, so that a client busy writing a line that is too
    /// long gets to read the refusal instead of a broken pipe.</summary>
    public async Task DiscardAsync(Socket client, CancellationToken cancel)
    {
        var chunk = new byte[ChunkBytes];
        while (await client.ReceiveAsync(chunk, SocketFlags.None, cancel) > 0)
        {
        }
    }
}
