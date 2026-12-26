using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Host.Crash;
using Sholto.Host.Stacks;

namespace Sholto.Host.Tests.SetLists;

/// <summary>What composing the whole app does with <c>Features.SetLists</c> off, and on, and with the assistant's screenshot switch.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class SetListFlagTests : IDisposable
{
    private const string ScreenshotSwitch = "SHOLTO_ASSISTANT_SCREENSHOTS";

    private readonly string _folder = Directory.CreateTempSubdirectory("slf").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>The AI assistant switch can let an assistant in later, so the picture does not depend on Features.Mcp.</summary>
    [Theory]
    [InlineData("{}", null, false)]
    [InlineData("""{ "Features": { "SetLists": false } }""", null, false)]
    [InlineData("{}", "1", true)]
    [InlineData("""{ "Features": { "Mcp": false } }""", "1", true)]
    public void The_window_picture_can_be_asked_for_only_with_its_environment_switch(string settings, string? environment, bool answered)
    {
        var queries = (IQueryRegistry)Compose(settings, environment).Sender;

        // The bus takes one handler per query: a second one is refused when the app's own is there.
        var refused = Record.Exception(() => queries.Register<CaptureMainWindow, Task<WindowPicture?>>(new NoPicture()));

        Assert.Equal(answered, refused is InvalidOperationException);
    }

    [Fact]
    public void Set_lists_are_on_until_settings_json_turns_them_off()
    {
        Assert.True(Compose("{}").Options.Feature.Value.SetLists);
        Assert.False(Compose("""{ "Features": { "SetLists": false } }""").Options.Feature.Value.SetLists);
    }

    /// <summary>The app reads settings.json from the user's config folder, so that is this test's own while it is built.</summary>
    private AppStack Compose(string settings, string? screenshots = null)
    {
        var savedSwitch = Environment.GetEnvironmentVariable(ScreenshotSwitch);
        Environment.SetEnvironmentVariable(ScreenshotSwitch, screenshots);
        var saved = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        Directory.CreateDirectory(Path.Combine(_folder, "sholto"));
        File.WriteAllText(Path.Combine(_folder, "sholto", "settings.json"), settings);
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", _folder);
        try
        {
            return new AppStackFactory(new CrashLogLocator(Path.Combine(_folder, "logs"))).Create();
        }
        finally
        {
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", saved);
            Environment.SetEnvironmentVariable(ScreenshotSwitch, savedSwitch);
        }
    }
}
