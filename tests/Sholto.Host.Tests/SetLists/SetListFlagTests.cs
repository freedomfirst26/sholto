using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Host.Crash;
using Sholto.Host.Stacks;

namespace Sholto.Host.Tests.SetLists;

/// <summary>What composing the whole app does with <c>Features.SetLists</c> off, on, and on beside <c>Features.Mcp</c> off.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class SetListFlagTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("slf").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>The AI assistant switch can let an assistant in later, so the picture does not depend on Features.Mcp.</summary>
    [Theory]
    [InlineData("{}", false)]
    [InlineData("""{ "Features": { "SetLists": true } }""", true)]
    [InlineData("""{ "Features": { "SetLists": true, "Mcp": false } }""", true)]
    public void The_window_picture_can_be_asked_for_only_with_set_lists_on(string settings, bool answered)
    {
        var queries = (IQueryRegistry)Compose(settings).Sender;

        // The bus takes one handler per query: a second one is refused when the app's own is there.
        var refused = Record.Exception(() => queries.Register<CaptureMainWindow, Task<WindowPicture?>>(new NoPicture()));

        Assert.Equal(answered, refused is InvalidOperationException);
    }

    [Fact]
    public void Set_lists_are_off_until_settings_json_turns_them_on()
    {
        Assert.False(Compose("{}").Options.Feature.Value.SetLists);
        Assert.True(Compose("""{ "Features": { "SetLists": true } }""").Options.Feature.Value.SetLists);
    }

    /// <summary>The app reads settings.json from the user's config folder, so that is this test's own while it is built.</summary>
    private AppStack Compose(string settings)
    {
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
        }
    }
}
