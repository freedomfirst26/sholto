using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.StateTools;

/// <summary>Builds the state-reading tools.</summary>
public interface IStateToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
