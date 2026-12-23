using Sholto.McpBridge.Serving;

namespace Sholto.McpBridge.Tests.Serving;

public sealed class BridgeOptionsTests
{
    [Fact]
    public void The_defaults_are_pinned()
    {
        var options = new BridgeOptions();

        Assert.Equal(1, options.ConnectTimeoutSeconds);
        Assert.Equal(50, options.ReplyTimeoutSeconds);
        Assert.Equal(3, options.WatchSeconds);
        Assert.Equal(1, options.LingerSeconds);
    }
}
