using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SongTools;

/// <summary>Builds the tools that read and analyse songs outside the decks.</summary>
public sealed class SongToolsFactory(ICommandSender sender, IQueryAsker asker, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : ISongToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly IOptions<McpOptions> _options = options;

    public IReadOnlyList<IMcpTool> Create() =>
    [
        new GetSongDetailsTool(_asker, new SongReplyWriter(), _replies, _options),
        new AnalyzeSongsTool(_sender, _asker, _snapshot, _replies, _options),
    ];
}
