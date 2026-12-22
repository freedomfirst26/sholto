using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class ReleaseAssetFactoryTests
{
    private const string Archive = "sholto-linux-x64.tar.gz";

    private readonly ReleaseAssetFactory _factory = new();

    [Fact]
    public void The_named_asset_becomes_the_release_asset()
    {
        var asset = _factory.Create("""
            { "tag_name": "v1.5.0", "assets": [
              { "name": "other.zip", "browser_download_url": "https://example.test/other.zip" },
              { "name": "sholto-linux-x64.tar.gz", "browser_download_url": "https://example.test/app.tar.gz" } ] }
            """, Archive, out var tag);

        Assert.Equal("v1.5.0", tag);
        Assert.Equal(new ReleaseAsset("v1.5.0", new Uri("https://example.test/app.tar.gz")), asset);
    }

    [Theory]
    [InlineData("""{ "tag_name": "v1.5.0" }""")]
    [InlineData("""{ "tag_name": "v1.5.0", "assets": [] }""")]
    public void A_release_without_the_archive_still_gives_its_tag(string json)
    {
        Assert.Null(_factory.Create(json, Archive, out var tag));
        Assert.Equal("v1.5.0", tag);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "tag_name": "" }""")]
    public void A_release_without_a_tag_is_refused(string json) =>
        Assert.Throws<KeyNotFoundException>(() => _factory.Create(json, Archive, out _));
}
