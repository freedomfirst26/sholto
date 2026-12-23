using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.LibraryTools;

/// <summary>Builds the library and load tools.</summary>
public interface ILibraryToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
