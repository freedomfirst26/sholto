using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.ScreenTools;

/// <summary>Builds the tools that show what is on the window.</summary>
public interface IScreenToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
