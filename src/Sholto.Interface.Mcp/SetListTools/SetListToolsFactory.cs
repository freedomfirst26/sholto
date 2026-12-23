using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Builds the set list tools.</summary>
public sealed class SetListToolsFactory(ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber, IAppSnapshot snapshot,
    IToolReplies replies, IOptions<McpOptions> options) : ISetListToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly IOptions<McpOptions> _options = options;

    public IReadOnlyList<IMcpTool> Create()
    {
        var writer = new SetListReplyWriter();
        var play = new SetPlayReplyWriter();
        var writes = new SetListWrites(_sender, new SetListReplies(_subscriber, _options, TimeProvider.System), writer, _replies, _options);
        return
        [
            new ListSetListsTool(_asker, _replies, _options),
            new GetSetListTool(_asker, writer, _replies, _options),
            new SaveSetListTool(writes, _replies, _options),
            new SetJoinsTool(writes, _options),
            new DeleteSetListTool(writes, _replies),
            new StartSetListTool(_sender, _snapshot, play, _replies, _options),
            new StopSetListTool(_sender, _snapshot, play, _replies),
        ];
    }
}
