using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.EffectTools;

/// <summary>Builds the Beat FX and transition tools.</summary>
public interface IEffectToolsFactory
{
    IReadOnlyList<IMcpTool> Create();
}
