using Sholto.Host.Configuration;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Host.Tests.Configuration;

/// <summary>The MCP adapter is on unless settings.json says otherwise, and its options are registered at their defaults.</summary>
public sealed class McpOptionsRegistrationTests
{
    [Fact]
    public void Mcp_is_on_by_default() => Assert.True(new FeatureOptions().Mcp);

    [Theory]
    [InlineData("""{ "Features": { "Mcp": true } }""", true)]
    [InlineData("""{ "Features": { "Mcp": false } }""", false)]
    [InlineData("""{ "Features": { "PhraseTransitions": true } }""", true)]
    [InlineData("{}", true)]
    public void The_mcp_flag_is_read_from_settings_json(string json, bool on)
    {
        var path = Path.Combine(Path.GetTempPath(), $"sholto-features-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, json);
            Assert.Equal(on, new FeatureOptionsReader(new RecordingLogFactory(), new FeatureOptionsFactory(), path).Read().Mcp);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void The_mcp_options_are_registered_at_their_defaults()
    {
        var options = new SholtoOptions(new RecordingLogFactory(), new FeatureOptions()).Mcp.Value;

        Assert.Equal(2, options.SettleFrames);
        Assert.Equal(3, options.PlayWaitSeconds);
        Assert.Equal(1, options.SeekWaitSeconds);
        Assert.Equal(2, options.CueSaveWaitSeconds);
        Assert.Equal(30, options.LoadWaitSeconds);
        Assert.Equal(10, options.SearchWaitSeconds);
        Assert.Equal(45, options.CallCeilingSeconds);
        Assert.Equal(5, options.ReadTimeoutSeconds);
        Assert.Equal(1048576, options.MaxRequestBytes);
        Assert.Equal(10, options.SearchLimit);
        Assert.Equal(50, options.SearchLimitMax);
        Assert.Equal(0.05, options.SeekToleranceSeconds);
        Assert.Equal(0.05, options.TempoToleranceBpm);
        Assert.Equal(10, options.MaxSongDetails);
        Assert.Equal(50, options.MaxAnalyzeSongs);
        Assert.Equal(100, options.MaxSetSongs);
        Assert.Equal(20, options.SetListWaitSeconds);
        Assert.Equal("screenshots", options.ScreenshotFolder);
        Assert.Equal("sholto-", options.ScreenshotPrefix);
        Assert.Equal(10, options.ScreenshotsKept);
        Assert.Equal(10, options.ScreenshotWaitSeconds);
        Assert.EndsWith("mcp.sock", options.SocketPath);
    }
}
