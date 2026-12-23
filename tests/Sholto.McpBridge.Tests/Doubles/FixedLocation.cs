using Sholto.McpBridge.Connection;

namespace Sholto.McpBridge.Tests.Doubles;

internal sealed class FixedLocation(string path) : ISocketLocation
{
    public string Path { get; } = path;
}
