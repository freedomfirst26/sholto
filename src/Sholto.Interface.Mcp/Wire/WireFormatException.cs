namespace Sholto.Interface.Mcp.Wire;

/// <summary>A request line broke the wire protocol; the message goes back to the sender.</summary>
public sealed class WireFormatException(string message) : Exception(message);
