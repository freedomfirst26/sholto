using Sholto.Data.Assistant;
using Sholto.Data.Messaging;
using Sholto.Host.Crash;
using Sholto.Host.Stacks;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>The composed app has the switch on its bus and listens to nobody until it is started.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class AssistantAccessRegistrationTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sag").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Building_the_app_registers_the_switch_and_opens_nothing()
    {
        var app = new AppStackFactory(new CrashLogLocator(Path.Combine(_folder, "logs"))).Create();
        var socket = Path.Combine(_folder, "m.sock");
        app.Options.Mcp.Value.SocketPath = socket; // never the real one, whatever happens below

        app.Sender.Send(new SetAssistantAccess(true, new Origin("test", "settings", "flick")));

        Assert.False(File.Exists(socket));
        // The bus takes one handler per command: a second one is refused because the switch is there.
        Assert.Throws<InvalidOperationException>(() => ((ICommandRegistry)app.Sender).Register(app.AssistantAccess));
        app.AssistantAccess.Dispose();
    }
}
