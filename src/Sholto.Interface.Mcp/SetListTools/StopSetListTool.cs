using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary><c>stop_set_list</c>: stop following the set list. The decks carry on as they are.</summary>
public sealed class StopSetListTool(ICommandSender sender, IAppSnapshot snapshot, ISetPlayReplyWriter writer, IToolReplies replies) : IMcpTool
{
    private const string Schema = """
        { "type": "object", "properties": {}, "required": [], "additionalProperties": false }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly ISetPlayReplyWriter _writer = writer;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new("stop_set_list",
        "Stop following the set list. No deck is touched: what plays keeps playing, and a transition the DJ queued stays queued. Does nothing when no set list is followed.", Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        if (_snapshot.SetPlay.Stage == SetPlayStage.Off) return new ToolOutcome(Standing());

        _sender.Send(new StopSetList(new Origin(InterfaceIds.Mcp, Descriptor.Name, "call")));
        return new ToolOutcome(() => _snapshot.SetPlay.Stage == SetPlayStage.Off
            ? Standing()
            : _replies.Error("the set list did not stop"));
    }

    private ToolResult Standing() => _replies.Body(json => _writer.Write(json, _snapshot.SetPlay));
}
