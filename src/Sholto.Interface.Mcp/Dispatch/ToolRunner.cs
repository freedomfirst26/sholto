using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.Data.Logging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Dispatch;

/// <summary>Hops a call onto the app thread and polls its outcome on the frame clock. Skeleton: every call is an error.</summary>
public sealed class ToolRunner(IToolCatalog catalog, IAppThread appThread, IFrameClock clock, IToolReplies replies,
    IOptions<McpOptions> options, TimeProvider time, ILog log) : IToolRunner, IFrameTickHandler
{
    private readonly IToolCatalog _catalog = catalog;
    private readonly IAppThread _appThread = appThread;
    private readonly IFrameClock _clock = clock;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;
    private readonly TimeProvider _time = time;
    private readonly ILog _log = log;

    public void Start()
    {
    }

    public Task<ToolResult> RunAsync(string name, JsonElement arguments, CancellationToken cancel) =>
        Task.FromResult(_replies.Error("not built yet"));

    public void OnFrame(DateTime now)
    {
    }

    public void Dispose()
    {
    }
}
