namespace Sholto.Interface.MainUI.Configuration;

/// <summary>How the top-bar MCP activity robot is shown, supplied via <c>IOptions&lt;McpActivityOptions&gt;</c>. Defaults live here.</summary>
public sealed class McpActivityOptions
{
    /// <summary>How long the robot stays lit after the last MCP call ends.</summary>
    public TimeSpan Hold { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>How often the robot re-checks the hold while it is lit.</summary>
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMilliseconds(250);
}