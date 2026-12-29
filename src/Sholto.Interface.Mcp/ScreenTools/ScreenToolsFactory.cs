using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.ScreenTools;

/// <summary>Builds the tools that show what is on the window.</summary>
public sealed class ScreenToolsFactory(IQueryAsker asker, IToolReplies replies, IOptions<McpOptions> options, TimeProvider time)
    : IScreenToolsFactory
{
    private readonly IQueryAsker _asker = asker;
    private readonly IToolReplies _replies = replies;
    private readonly IOptions<McpOptions> _options = options;
    private readonly TimeProvider _time = time;

    public IReadOnlyList<IMcpTool> Create() =>
        [new ScreenshotTool(_asker, _replies, new ScreenshotStore(_options, _time), _options)];
}
