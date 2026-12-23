using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sholto.Host.Tests.SetLists;

/// <summary>Claude's side: one connection per request, as the bridge makes them.</summary>
internal sealed class SocketConversation(string socketPath)
{
    private readonly string _socketPath = socketPath;

    public async Task<JsonElement[]> ListToolsAsync() =>
        [.. (await AskAsync("""{"v":1,"op":"list"}""")).GetProperty("tools").EnumerateArray()];

    /// <summary>The tool's reply; the test fails if it is an error.</summary>
    public async Task<JsonElement> CallAsync(string tool, JsonObject? arguments = null)
    {
        var reply = await SendAsync(tool, arguments);
        Assert.False(reply.GetProperty("isError").GetBoolean(), reply.GetRawText());
        return reply.GetProperty("result");
    }

    /// <summary>The tool's error text; the test fails if it worked.</summary>
    public async Task<string?> RefusalAsync(string tool, JsonObject arguments)
    {
        var reply = await SendAsync(tool, arguments);
        Assert.True(reply.GetProperty("isError").GetBoolean(), reply.GetRawText());
        return reply.GetProperty("result").GetProperty("error").GetString();
    }

    private async Task<JsonElement> SendAsync(string tool, JsonObject? arguments)
    {
        var request = new JsonObject { ["v"] = 1, ["op"] = "call", ["name"] = tool, ["arguments"] = arguments ?? [] };
        var reply = await AskAsync(request.ToJsonString());
        Assert.True(reply.GetProperty("ok").GetBoolean(), reply.GetRawText());
        return reply;
    }

    private async Task<JsonElement> AskAsync(string line)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        using var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await client.ConnectAsync(new UnixDomainSocketEndPoint(_socketPath), limit.Token);
        await using var stream = new NetworkStream(client);
        await stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), limit.Token);
        using var reader = new StreamReader(stream);
        return JsonElement.Parse(await reader.ReadLineAsync(limit.Token) ?? "");
    }
}
