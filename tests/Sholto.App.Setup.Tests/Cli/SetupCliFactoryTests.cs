using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.Setup.Cli;

namespace Sholto.App.Setup.Tests.Cli;

public sealed class SetupCliFactoryTests
{
    [Fact]
    public void It_builds_without_touching_the_network()
    {
        Assert.NotNull(new SetupCliFactory().Create());

        var handler = new StubHttpHandler();
        using var temp = new TempFolder();
        var options = new SetupOptions();
        var flows = new SetupFlowFactory(options, new HttpClient(handler),
            new InstallLayoutFactory(options, temp.Path),
            new StringWriter(), new StringReader(""), interactive: false);

        foreach (var verb in Enum.GetValues<SetupVerb>())
            Assert.NotNull(flows.Create(new SetupRequest(verb, null, null, false, false, false, false)));

        Assert.Equal(0, handler.TotalRequests);
    }
}
