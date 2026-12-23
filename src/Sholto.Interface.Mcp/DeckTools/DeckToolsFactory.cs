using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.DeckTools;

/// <summary>Builds the deck tools: play, pause, seek, set_tempo and sync.</summary>
public sealed class DeckToolsFactory(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : IDeckToolsFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly IOptions<McpOptions> _options = options;

    public IReadOnlyList<IMcpTool> Create() =>
    [
        new PlayTool(_sender, _snapshot, _replies, _options),
        new PauseTool(_sender, _snapshot, _replies, _options),
        new SeekTool(_sender, _snapshot, _replies, _options),
        new SetTempoTool(_sender, _snapshot, _replies, _options),
        new SyncTool(_sender, _snapshot, _replies),
    ];
}
