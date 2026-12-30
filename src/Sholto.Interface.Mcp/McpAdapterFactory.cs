using Microsoft.Extensions.Options;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.CueTools;
using Sholto.Interface.Mcp.DeckTools;
using Sholto.Interface.Mcp.Dispatch;
using Sholto.Interface.Mcp.EffectTools;
using Sholto.Interface.Mcp.Endpoint;
using Sholto.Interface.Mcp.LibraryTools;
using Sholto.Interface.Mcp.MixerTools;
using Sholto.Interface.Mcp.Replies;
using Sholto.Interface.Mcp.ScreenTools;
using Sholto.Interface.Mcp.SetListTools;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.SongTools;
using Sholto.Interface.Mcp.StateTools;
using Sholto.Interface.Mcp.Tooling;
using Sholto.Interface.Mcp.Wire;

namespace Sholto.Interface.Mcp;

/// <summary>Builds the MCP adapter over the bus. A tool group adds a tool by returning it from its own factory; this
/// list of groups does not change.</summary>
public sealed class McpAdapterFactory(
    ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber, IAppThread appThread, IFrameClock clock,
    IOptions<McpOptions> options, ILogFactory logs, TimeProvider time, bool phraseTransitions, bool setLists, bool screenshots) : IMcpAdapterFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IAppThread _appThread = appThread;
    private readonly IFrameClock _clock = clock;
    private readonly IOptions<McpOptions> _options = options;
    private readonly ILogFactory _logs = logs;
    private readonly TimeProvider _time = time;
    private readonly bool _phraseTransitions = phraseTransitions;
    private readonly bool _setLists = setLists;
    private readonly bool _screenshots = screenshots;

    public IMcpAdapter Create()
    {
        var log = _logs.Create("Mcp");
        var snapshot = new AppSnapshot(_subscriber, _phraseTransitions);
        var replies = new ToolReplies(snapshot);
        var setListReplies = _setLists ? new SetListReplies(_subscriber, _options, _time) : null;
        var catalog = new ToolCatalog([
            .. new StateToolsFactory(snapshot, replies).Create(),
            .. new LibraryToolsFactory(_sender, _asker, snapshot, replies, _options, _setLists).Create(),
            .. new DeckToolsFactory(_sender, snapshot, replies, _options).Create(),
            .. new CueToolsFactory(_sender, snapshot, replies, _options).Create(),
            .. new MixerToolsFactory(_sender, snapshot, replies).Create(),
            .. new EffectToolsFactory(_sender, snapshot, replies).Create(),
            // For working on Sholto: only with SHOLTO_ASSISTANT_SCREENSHOTS=1.
            .. _screenshots ? new ScreenToolsFactory(_asker, replies, _options, _time).Create() : [],
            // Behind Features.SetLists.
            .. _setLists ? new SongToolsFactory(_sender, _asker, snapshot, replies, _options).Create() : [],
            .. setListReplies is not null ? new SetListToolsFactory(_sender, _asker, setListReplies, snapshot, replies, _options).Create() : [],
        ]);
        var runner = new ToolRunner(catalog, _appThread, _clock, replies, _options, _time, log, _subscriber as IEventPublisher);
        var endpoint = new SocketEndpoint(catalog, runner, new WireCodec(), _options, log);
        return new McpAdapter(snapshot, runner, endpoint, setListReplies);
    }
}
