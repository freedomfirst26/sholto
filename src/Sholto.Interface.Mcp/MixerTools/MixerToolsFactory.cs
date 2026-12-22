using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.MixerTools;

/// <summary>Builds the mixer and stem tools. Skeleton: there are none yet.</summary>
public sealed class MixerToolsFactory(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMixerToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public IReadOnlyList<IMcpTool> Create() => [];
}
