using System.IO.Pipelines;
using System.Text;
using ModelContextProtocol.Server;
using Sholto.McpBridge.Relay;
using Sholto.McpBridge.Serving;
using Sholto.McpBridge.Tests.Doubles;

namespace Sholto.McpBridge.Tests.Serving;

public sealed class LingeringInputTests
{
    [Fact]
    public async Task A_request_piped_in_by_a_script_that_closes_at_once_is_still_answered()
    {
        const string initialize = """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"t","version":"0"}}}""";
        var cancel = TestContext.Current.CancellationToken;
        var relay = new ToolRelay(new FakeAppClient(FakeAppClient.Unreachable()), new FixedLocation("/run/x.sock"));
        var input = new LingeringInput(new MemoryStream(Encoding.UTF8.GetBytes(initialize + "\n")), TimeSpan.FromSeconds(3));
        var output = new Pipe();
        await using var transport = new StreamServerTransport(input, output.Writer.AsStream());
        await using var server = new BridgeServerFactory(relay, "1.2.3").Create(transport);

        var serving = server.RunAsync(cancel);
        var line = await new StreamReader(output.Reader.AsStream()).ReadLineAsync(cancel).AsTask().WaitAsync(TimeSpan.FromSeconds(20), cancel);

        Assert.Contains("\"name\":\"sholto\"", line);
        await serving.WaitAsync(TimeSpan.FromSeconds(20), cancel);
    }
}
