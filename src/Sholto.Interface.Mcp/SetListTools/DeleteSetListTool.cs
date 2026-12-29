using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary><c>delete_set_list</c>: delete a set list, once the caller confirms.</summary>
public sealed class DeleteSetListTool(ISetListWrites writes, IToolReplies replies) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "set_id": { "type": "string", "description": "The set list's set_id." },
            "revision": { "type": "integer", "minimum": 1, "description": "The revision you last read." },
            "confirm": { "type": "boolean", "description": "Must be true: the set list cannot be brought back." }
          },
          "required": ["set_id", "revision", "confirm"],
          "additionalProperties": false
        }
        """;

    private readonly ISetListWrites _writes = writes;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new("delete_set_list",
        "Delete a set list and its joins for good; the songs stay in the library. It needs confirm: true, and a stale revision is refused.",
        Schema, Destructive: true);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var setId = arguments.Id("set_id");
        var revision = arguments.Whole("revision", 1, int.MaxValue);
        if (!arguments.Flag("confirm"))
            return new ToolOutcome(_replies.Error("delete_set_list removes the set list and its joins for good; call it again with confirm: true"));

        var request = Guid.NewGuid();
        return _writes.Send(request, new DeleteSetList(request, setId, revision, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call")));
    }
}
