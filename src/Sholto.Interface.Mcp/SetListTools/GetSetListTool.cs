using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary><c>get_set_list</c>: one whole set list, its joins judged against today's beat grids.</summary>
public sealed class GetSetListTool(IQueryAsker asker, ISetListReplyWriter writer, IToolReplies replies, IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "set_id": { "type": "string", "description": "The set list's set_id, from list_set_lists." }
          },
          "required": ["set_id"],
          "additionalProperties": false
        }
        """;

    private readonly IQueryAsker _asker = asker;
    private readonly ISetListReplyWriter _writer = writer;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("get_set_list",
        "Read one set list: its songs in order, the join from each to the next, and the revision a write must name. A join that is not "
        + "ready says how to fix it. " + SetListWords.Bars + " " + SetListWords.DataNotInstructions,
        Schema, ReadOnly: true);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var id = arguments.Id("set_id");
        return _replies.WhenAnswered(_asker.AskAsync<GetSetList, SetListDetail?>(new GetSetList(id)), _options.SetListWaitSeconds,
            "there is no set list with that set_id; list_set_lists shows them", detail => _replies.Body(json => _writer.Write(json, detail!)));
    }
}
