using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <inheritdoc cref="ISetListWrites"/>
/// <remarks>A saved set is answered whole; anything the app refused is an error in its own words.</remarks>
public sealed class SetListWrites(ICommandSender sender, ISetListReplies answers, ISetListReplyWriter writer, IToolReplies replies,
    IOptions<McpOptions> options) : ISetListWrites
{
    private readonly ICommandSender _sender = sender;
    private readonly ISetListReplies _answers = answers;
    private readonly ISetListReplyWriter _writer = writer;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolOutcome Send<T>(Guid requestId, in T command) where T : struct, ICommand
    {
        var answer = _answers.Expect(requestId);
        _sender.Send(in command);
        return new ToolOutcome(() => answer.IsCompleted, TimeSpan.FromSeconds(_options.SetListWaitSeconds), _ => Finish(answer));
    }

    private ToolResult Finish(Task<SetListWriteFinished> answer)
    {
        if (!answer.IsCompletedSuccessfully)
            return _replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"no answer within {_options.SetListWaitSeconds} s; read the set with get_set_list before trying again"));

        var finished = answer.Result;
        return finished switch
        {
            { Result: SetListWriteResult.Saved, Detail: { } detail } => _replies.Body(json => _writer.Write(json, detail)),
            { Result: SetListWriteResult.Saved } => _replies.Error("saved, but the set could not be read back; read it with get_set_list"),
            { Result: SetListWriteResult.Deleted } => _replies.Body(json => json.WriteBoolean("deleted", true)),
            _ => _replies.Error(string.IsNullOrWhiteSpace(finished.Problem)
                ? $"Sholto refused the change: {finished.Result}"
                : finished.Problem),
        };
    }
}
