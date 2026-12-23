using Sholto.McpBridge.Connection;

namespace Sholto.McpBridge.Tests.Connection;

/// <summary>The bridge finds the socket by the same rule as the app: McpOptionsFactoryTests (Sholto.Host.Tests) has the same cases.</summary>
public sealed class SocketLocationTests
{
    [Theory]
    [InlineData("/x/y.sock", "/run/user/1000", "/x/y.sock")]
    [InlineData(null, "/run/user/1000", "/run/user/1000/sholto/mcp.sock")]
    [InlineData("", "/run/user/1000", "/run/user/1000/sholto/mcp.sock")]
    [InlineData(null, null, "/home/u/.config/sholto/run/mcp.sock")]
    public void The_socket_path_follows_the_environment(string? socket, string? runtimeDir, string expected)
    {
        var env = new Dictionary<string, string?> { ["SHOLTO_MCP_SOCKET"] = socket, ["XDG_RUNTIME_DIR"] = runtimeDir };

        Assert.Equal(expected, new SocketLocation(env.GetValueOrDefault, "/home/u/.config").Path);
    }
}
