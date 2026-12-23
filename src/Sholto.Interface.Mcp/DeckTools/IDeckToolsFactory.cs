using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.DeckTools;

/// <summary>Builds the deck tools.</summary>
public interface IDeckToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
