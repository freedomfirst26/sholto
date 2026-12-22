using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.DeckTools;

/// <summary>Builds the deck tools. Skeleton: there are none yet.</summary>
public sealed class DeckToolsFactory(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : IDeckToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public IReadOnlyList<IMcpTool> Create() => [];
}
