using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.LibraryTools;

/// <summary>Builds the library and load tools.</summary>
public sealed class LibraryToolsFactory(ICommandSender sender, IQueryAsker asker, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : ILibraryToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly IOptions<McpOptions> _options = options;

    public IReadOnlyList<IMcpTool> Create() =>
    [
        new SearchLibraryTool(_asker, _replies, _options),
        new LoadTrackTool(_sender, _snapshot, _replies, _options),
        new UndoLoadTool(_sender, _replies),
        new SetTrackRatingTool(_sender, _replies),
        new AddTrackTagTool(_sender, _replies),
        new RemoveTrackTagTool(_sender, _replies),
    ];
}
