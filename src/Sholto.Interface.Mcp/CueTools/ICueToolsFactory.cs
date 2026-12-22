using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Builds the cue and loop tools.</summary>
public interface ICueToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
