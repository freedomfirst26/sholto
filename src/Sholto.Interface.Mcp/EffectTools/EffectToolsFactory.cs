using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.EffectTools;

/// <summary>Builds the Beat FX and transition tools.</summary>
public sealed class EffectToolsFactory(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IEffectToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public IReadOnlyList<IMcpTool> Create() =>
    [
        new SetBeatFxTool(_sender, _snapshot, _replies),
        new QueueTransitionTool(_sender, _snapshot, _replies),
        new CancelTransitionTool(_sender, _snapshot, _replies),
    ];
}
