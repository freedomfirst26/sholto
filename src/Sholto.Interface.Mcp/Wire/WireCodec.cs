using System.Buffers;
using System.Text.Json;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Wire;

/// <summary>The line protocol over System.Text.Json's reader and writer.</summary>
public sealed class WireCodec : IWireCodec
{
    private const int ProtocolVersion = 1;
    private const string NotJson = "request is not JSON";

    public WireRequest Decode(ReadOnlySpan<byte> line)
    {
        try
        {
            return Request(Root(line));
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            // InvalidOperationException: a string that is not valid Unicode, found only when it is read.
            throw new WireFormatException(NotJson);
        }
    }

    public byte[] Encode(WireReply reply)
    {
        var line = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(line))
        {
            writer.WriteStartObject();
            writer.WriteNumber("v", ProtocolVersion);
            if (reply.Tools is { } tools)
                WriteTools(writer, tools);
            else if (reply.Result is { } result)
                WriteResult(writer, result);
            else
                WriteFailure(writer, reply.Error);
            writer.WriteEndObject();
        }

        line.Write("\n"u8);
        return line.WrittenSpan.ToArray();
    }

    private JsonElement Root(ReadOnlySpan<byte> line)
    {
        var reader = new Utf8JsonReader(line);
        var root = JsonElement.ParseValue(ref reader);
        // Reading on throws when anything but whitespace follows the value.
        reader.Read();
        return root;
    }

    private WireRequest Request(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new WireFormatException("request must be an object");
        if (!root.TryGetProperty("v", out var version) || version.ValueKind != JsonValueKind.Number
            || !version.TryGetInt32(out var number) || number != ProtocolVersion)
            throw new WireFormatException("unsupported protocol version");

        var op = Text(root, "op");
        return op switch
        {
            "list" => new WireRequest(op, "", JsonElement.Parse("{}")),
            "call" => Call(root, op),
            _ => throw new WireFormatException($"unknown op '{op}'"),
        };
    }

    private WireRequest Call(JsonElement root, string op)
    {
        var name = Text(root, "name");
        if (string.IsNullOrWhiteSpace(name))
            throw new WireFormatException("call needs a name");
        if (!root.TryGetProperty("arguments", out var arguments))
            return new WireRequest(op, name, JsonElement.Parse("{}"));
        if (arguments.ValueKind != JsonValueKind.Object)
            throw new WireFormatException("arguments must be an object");
        return new WireRequest(op, name, arguments.Clone());
    }

    /// <summary>The text of a member, or "" when it is missing or not text.</summary>
    private string Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private void WriteTools(Utf8JsonWriter writer, IReadOnlyList<ToolDescriptor> tools)
    {
        writer.WriteBoolean("ok", true);
        writer.WriteStartArray("tools");
        foreach (var tool in tools)
        {
            writer.WriteStartObject();
            writer.WriteString("name", tool.Name);
            writer.WriteString("description", tool.Description);
            writer.WritePropertyName("inputSchema");
            WriteRaw(writer, tool.InputSchema);
            writer.WriteBoolean("readOnly", tool.ReadOnly);
            writer.WriteBoolean("destructive", tool.Destructive);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private void WriteResult(Utf8JsonWriter writer, ToolResult result)
    {
        writer.WriteBoolean("ok", true);
        writer.WriteBoolean("isError", result.IsError);
        writer.WritePropertyName("result");
        WriteRaw(writer, result.Json);
    }

    private void WriteFailure(Utf8JsonWriter writer, string? error)
    {
        writer.WriteBoolean("ok", false);
        writer.WriteString("error", error);
    }

    /// <summary>Embeds JSON text on one line. Schemas are multi-line raw strings; in valid JSON a line break is only ever
    /// whitespace, so a space means the same.</summary>
    private void WriteRaw(Utf8JsonWriter writer, string json) =>
        writer.WriteRawValue(json.Replace('\r', ' ').Replace('\n', ' '));
}
