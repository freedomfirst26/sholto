using Sholto.Interface.Mcp;

namespace Sholto.Host.Configuration;

/// <summary>Builds the <see cref="McpOptions"/>: the defaults, plus the socket path by the same rule as the bridge's
/// SocketLocation (Sholto.McpBridge):
/// <c>SHOLTO_MCP_SOCKET</c>, else <c>sholto/mcp.sock</c> in <c>XDG_RUNTIME_DIR</c>, else <c>sholto/run/mcp.sock</c> in the
/// config folder (<c>~/.config</c>). An empty variable counts as unset.</summary>
public sealed class McpOptionsFactory(Func<string, string?> env, string configFolder) : IMcpOptionsFactory
{
    private readonly Func<string, string?> _env = env;
    private readonly string _configFolder = configFolder;

    public McpOptions Create() => new() { SocketPath = SocketPath() };

    private string SocketPath() =>
        _env("SHOLTO_MCP_SOCKET") is { Length: > 0 } socket ? socket
        : _env("XDG_RUNTIME_DIR") is { Length: > 0 } runtime ? Path.Combine(runtime, "sholto", "mcp.sock")
        : Path.Combine(_configFolder, "sholto", "run", "mcp.sock");
}
