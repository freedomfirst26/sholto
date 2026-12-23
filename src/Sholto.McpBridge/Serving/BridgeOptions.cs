namespace Sholto.McpBridge.Serving;

/// <summary>The bridge's timings.</summary>
public sealed class BridgeOptions
{
    public double ConnectTimeoutSeconds { get; set; } = 1;

    /// <summary>Above the app's own 45 s ceiling on a call, so the app's explanation arrives first.</summary>
    public double ReplyTimeoutSeconds { get; set; } = 50;

    /// <summary>How often the bridge looks whether Sholto came or went.</summary>
    public double WatchSeconds { get; set; } = 3;

    /// <summary>How long the bridge goes on answering after its input closes.</summary>
    public double LingerSeconds { get; set; } = 1;
}
