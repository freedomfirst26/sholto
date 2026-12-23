using Sholto.Host.Configuration;

namespace Sholto.Host.Tests.Configuration;

/// <summary>The app puts the socket where the bridge looks: SocketLocationTests (Sholto.McpBridge.Tests) has the same cases.</summary>
public sealed class McpOptionsFactoryTests
{
    [Theory]
    [InlineData("/x/y.sock", "/run/user/1000", "/x/y.sock")]
    [InlineData(null, "/run/user/1000", "/run/user/1000/sholto/mcp.sock")]
    [InlineData("", "/run/user/1000", "/run/user/1000/sholto/mcp.sock")]
    [InlineData(null, null, "/home/u/.config/sholto/run/mcp.sock")]
    public void The_socket_path_follows_the_environment(string? socket, string? runtimeDir, string expected)
    {
        var env = new Dictionary<string, string?> { ["SHOLTO_MCP_SOCKET"] = socket, ["XDG_RUNTIME_DIR"] = runtimeDir };

        Assert.Equal(expected, new McpOptionsFactory(env.GetValueOrDefault, "/home/u/.config").Create().SocketPath);
    }
}
