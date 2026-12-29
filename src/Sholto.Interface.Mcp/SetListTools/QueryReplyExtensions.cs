using System.Globalization;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Turns a query answered by a task into a tool's outcome.</summary>
internal static class QueryReplyExtensions
{
    /// <summary>Waits for <paramref name="query"/>, then answers with <paramref name="then"/>. A query that failed, or found
    /// nothing, answers the error <paramref name="nothing"/>.</summary>
    public static ToolOutcome WhenAnswered<T>(this IToolReplies replies, Task<T> query, double waitSeconds, string nothing,
        Func<T, ToolResult> then) =>
        new(() => query.IsCompleted, TimeSpan.FromSeconds(waitSeconds), reached =>
        {
            if (!reached)
                return replies.Error(string.Create(CultureInfo.InvariantCulture, $"no answer within {waitSeconds} s; try again"));
            if (!query.IsCompletedSuccessfully) return replies.Error(SetListWords.NotReady);
            return query.Result is { } answer ? then(answer) : replies.Error(nothing);
        });
}
