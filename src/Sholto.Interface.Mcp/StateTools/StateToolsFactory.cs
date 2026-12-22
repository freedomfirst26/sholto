using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.StateTools;

/// <summary>Builds the state-reading tools. Skeleton: there are none yet.</summary>
public sealed class StateToolsFactory(IAppSnapshot snapshot, IToolReplies replies) : IStateToolsFactory
{
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public IReadOnlyList<IMcpTool> Create() => [];
}
