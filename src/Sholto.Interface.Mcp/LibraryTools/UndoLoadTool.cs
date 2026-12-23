using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.LibraryTools;

/// <summary>Undoes the last load, within the app's own undo window.</summary>
public sealed class UndoLoadTool(ICommandSender sender, IToolReplies replies) : IMcpTool
{
    private const string Schema = """
        { "type": "object", "properties": {}, "required": [], "additionalProperties": false }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new("undo_load",
        "Undo the last load, within Sholto's 10 second undo window.", Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        _sender.Send(new UndoLastLoad(new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", Origin.NoDeck)));
        return new ToolOutcome(() => _replies.State());
    }
}
