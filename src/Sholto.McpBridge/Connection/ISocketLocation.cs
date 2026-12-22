namespace Sholto.McpBridge.Connection;

/// <summary>Where the running Sholto listens.</summary>
public interface ISocketLocation
{
    /// <summary>The Unix socket's full path.</summary>
    string Path { get; }
}
