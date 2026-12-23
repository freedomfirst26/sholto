using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Builds the set list tools. There are none yet.</summary>
public sealed class SetListToolsFactory(ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber, IAppSnapshot snapshot,
    IToolReplies replies, IOptions<McpOptions> options) : ISetListToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly IOptions<McpOptions> _options = options;

    public IReadOnlyList<IMcpTool> Create() => [];
}
