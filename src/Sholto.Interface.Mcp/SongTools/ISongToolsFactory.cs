using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SongTools;

/// <summary>Builds the tools that read and analyse songs outside the decks.</summary>
public interface ISongToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
