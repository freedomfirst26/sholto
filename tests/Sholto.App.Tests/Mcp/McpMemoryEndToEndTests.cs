using System.Text.Json;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Tests.Mcp;

/// <summary>A memory cue's life through the MCP tools, checked against the library database at each step.</summary>
public sealed class McpMemoryEndToEndTests
{
    [Fact]
    public async Task A_named_cue_is_saved_edited_and_deleted_by_the_id_the_tool_gave()
    {
        using var rig = new McpMemoryRig();
        await rig.StartAsync();
        Assert.Empty(await rig.StoredAsync());

        var saved = await rig.CallAsync("set_memory_cue", """{"deck":1,"name":"Vocals in","colour":"blue"}""");

        var cue = Assert.Single(Cues(saved));
        var id = cue.GetProperty("id").GetInt32();
        Assert.True(id > 0);
        Assert.Equal($"memory cue {id} set at 32.0 s", saved.GetProperty("note").GetString());
        Assert.Equal("Vocals in", cue.GetProperty("name").GetString());
        Assert.Equal([new MemoryPoint(id, 32, null, CueColour.Blue, "Vocals in", false)], await rig.StoredAsync());

        var edited = await rig.CallAsync("edit_memory_cue", $$"""{"deck":1,"id":{{id}},"name":"Drop"}""");

        Assert.Equal("Drop", Assert.Single(Cues(edited)).GetProperty("name").GetString());
        Assert.Equal([new MemoryPoint(id, 32, null, CueColour.Blue, "Drop", false)], await rig.StoredAsync());

        var deleted = await rig.CallAsync("delete_memory_cue", $$"""{"deck":1,"id":{{id}},"confirm":true}""");

        Assert.Empty(Cues(deleted));
        Assert.Empty(await rig.StoredAsync());
    }

    private JsonElement[] Cues(JsonElement reply) =>
        [.. reply.GetProperty("deck").GetProperty("memory_cues").EnumerateArray()];
}
