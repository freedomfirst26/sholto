using System.Text;
using System.Text.Json;
using Sholto.Interface.Mcp.Tooling;
using Sholto.Interface.Mcp.Wire;

namespace Sholto.Interface.Mcp.Tests.Wire;

/// <summary>The line protocol: what a request decodes to, its exact faults, and the exact reply lines.</summary>
public sealed class WireCodecTests
{
    private readonly WireCodec _codec = new();

    [Fact]
    public void A_list_request_decodes() =>
        Assert.Equal("list", _codec.Decode("""{"v":1,"op":"list"}"""u8).Op);

    [Fact]
    public void A_call_decodes_its_name_and_arguments()
    {
        var request = _codec.Decode("""{"v":1,"op":"call","name":"play","arguments":{"deck":2}}"""u8);

        Assert.Equal("call", request.Op);
        Assert.Equal("play", request.Name);
        Assert.Equal(2, request.Arguments.GetProperty("deck").GetInt32());
    }

    [Fact]
    public void A_call_without_arguments_gets_an_empty_object()
    {
        var request = _codec.Decode("""{"v":1,"op":"call","name":"get_state"}"""u8);

        Assert.Equal(JsonValueKind.Object, request.Arguments.ValueKind);
        Assert.Empty(request.Arguments.EnumerateObject());
    }

    [Fact]
    public void Arguments_outlive_the_request_buffer()
    {
        var buffer = """{"v":1,"op":"call","name":"play","arguments":{"deck":2}}"""u8.ToArray();

        var request = _codec.Decode(buffer);
        Array.Clear(buffer);

        Assert.Equal(2, request.Arguments.GetProperty("deck").GetInt32());
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("""{"v":1,"op":"list"} extra""")]
    [InlineData("""{"v":1,"op":"\ud800"}""")]
    public void A_line_that_is_not_json_is_a_fault(string line) => AssertFault("request is not JSON", line);

    [Fact]
    public void A_line_that_is_not_an_object_is_a_fault() => AssertFault("request must be an object", "[1]");

    [Theory]
    [InlineData("""{"op":"list"}""")]
    [InlineData("""{"v":2,"op":"list"}""")]
    [InlineData("""{"v":"1","op":"list"}""")]
    public void Another_protocol_version_is_a_fault(string line) => AssertFault("unsupported protocol version", line);

    [Theory]
    [InlineData("""{"v":1,"op":"stop"}""", "unknown op 'stop'")]
    [InlineData("""{"v":1}""", "unknown op ''")]
    public void An_unknown_op_is_a_fault(string line, string message) => AssertFault(message, line);

    [Theory]
    [InlineData("""{"v":1,"op":"call"}""")]
    [InlineData("""{"v":1,"op":"call","name":" "}""")]
    [InlineData("""{"v":1,"op":"call","name":7}""")]
    public void A_call_without_a_name_is_a_fault(string line) => AssertFault("call needs a name", line);

    [Fact]
    public void Arguments_that_are_not_an_object_are_a_fault() =>
        AssertFault("arguments must be an object", """{"v":1,"op":"call","name":"play","arguments":[2]}""");

    [Fact]
    public void A_result_encodes_to_one_exact_line() =>
        Assert.Equal("""{"v":1,"ok":true,"isError":true,"result":{"error":"x"}}""" + "\n",
            Encoded(new WireReply(null, new ToolResult(true, """{"error":"x"}"""), null)));

    [Fact]
    public void A_failure_encodes_to_one_exact_line() =>
        Assert.Equal("""{"v":1,"ok":false,"error":"boom"}""" + "\n", Encoded(new WireReply(null, null, "boom")));

    [Fact]
    public void A_tool_list_embeds_each_schema_as_json()
    {
        var tool = new ToolDescriptor("play", "Start a deck", """{"type":"object"}""", ReadOnly: false, Destructive: true);

        using var reply = JsonDocument.Parse(Encoded(new WireReply([tool], null, null)));

        var listed = reply.RootElement.GetProperty("tools")[0];
        Assert.Equal("play", listed.GetProperty("name").GetString());
        Assert.Equal("Start a deck", listed.GetProperty("description").GetString());
        Assert.Equal("object", listed.GetProperty("inputSchema").GetProperty("type").GetString());
        Assert.False(listed.GetProperty("readOnly").GetBoolean());
        Assert.True(listed.GetProperty("destructive").GetBoolean());
    }

    [Fact]
    public void A_schema_written_over_several_lines_stays_on_one_line()
    {
        var tool = new ToolDescriptor("play", "", "{\r\n  \"type\": \"object\"\n}");

        var line = Encoded(new WireReply([tool], null, null));

        Assert.Equal(line.Length - 1, line.IndexOf('\n'));
        Assert.DoesNotContain('\r', line);
        using var reply = JsonDocument.Parse(line);
        Assert.Equal("object", reply.RootElement.GetProperty("tools")[0].GetProperty("inputSchema").GetProperty("type").GetString());
    }

    private string Encoded(WireReply reply) => Encoding.UTF8.GetString(_codec.Encode(reply));

    private void AssertFault(string message, string line)
    {
        var ex = Assert.Throws<WireFormatException>(() => _codec.Decode(Encoding.UTF8.GetBytes(line)));
        Assert.Equal(message, ex.Message);
    }
}
