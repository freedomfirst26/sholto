using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Builds the set list tools.</summary>
public interface ISetListToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
