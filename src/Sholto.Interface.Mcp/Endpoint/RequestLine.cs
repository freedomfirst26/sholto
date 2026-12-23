namespace Sholto.Interface.Mcp.Endpoint;

/// <summary>What a client sent: its line without the newline, or null <paramref name="Bytes"/> when there is none,
/// because the line was too long or the client left before ending it.</summary>
public readonly record struct RequestLine(byte[]? Bytes, bool TooLong);
