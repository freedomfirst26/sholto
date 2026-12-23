using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.MixerTools;

/// <summary>Builds the mixer and stem tools.</summary>
public interface IMixerToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
