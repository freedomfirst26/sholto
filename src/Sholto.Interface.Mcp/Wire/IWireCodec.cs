namespace Sholto.Interface.Mcp.Wire;

/// <summary>The socket's line protocol: one JSON object per line, UTF-8.</summary>
public interface IWireCodec
{
    /// <exception cref="WireFormatException">The line is not a valid request.</exception>
    WireRequest Decode(ReadOnlySpan<byte> line);

    /// <summary>One line, ending in a newline.</summary>
    byte[] Encode(WireReply reply);
}
