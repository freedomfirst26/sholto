using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Builds the cue and loop tools.</summary>
public sealed class CueToolsFactory(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : ICueToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly IOptions<McpOptions> _options = options;

    public IReadOnlyList<IMcpTool> Create() =>
    [
        new CueTool(_sender, _snapshot, _replies),
        new SetHotCueTool(_sender, _snapshot, _replies),
        new JumpToHotCueTool(_sender, _snapshot, _replies, _options),
        new DeleteHotCueTool(_sender, _snapshot, _replies),
        new SetLoopTool(_sender, _snapshot, _replies),
        new ExitLoopTool(_sender, _snapshot, _replies),
    ];
}
