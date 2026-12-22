namespace Sholto.McpBridge.Connection;

/// <summary>The socket path, by the same rule as the app's McpOptionsFactory (Sholto.Host):
/// <c>SHOLTO_MCP_SOCKET</c>, else <c>sholto/mcp.sock</c> in <c>XDG_RUNTIME_DIR</c>, else <c>sholto/run/mcp.sock</c> in the
/// config folder (<c>~/.config</c>). An empty variable counts as unset.</summary>
public sealed class SocketLocation(Func<string, string?> env, string configFolder) : ISocketLocation
{
    private readonly Func<string, string?> _env = env;
    private readonly string _configFolder = configFolder;

    public string Path =>
        _env("SHOLTO_MCP_SOCKET") is { Length: > 0 } socket ? socket
        : _env("XDG_RUNTIME_DIR") is { Length: > 0 } runtime ? System.IO.Path.Combine(runtime, "sholto", "mcp.sock")
        : System.IO.Path.Combine(_configFolder, "sholto", "run", "mcp.sock");
}
