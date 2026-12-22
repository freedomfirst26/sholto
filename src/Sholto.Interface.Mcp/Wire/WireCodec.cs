namespace Sholto.Interface.Mcp.Wire;

/// <summary>The line protocol over System.Text.Json. Skeleton: it refuses every request.</summary>
public sealed class WireCodec : IWireCodec
{
    public WireRequest Decode(ReadOnlySpan<byte> line) => throw new WireFormatException("not built yet");

    public byte[] Encode(WireReply reply) => [];
}
