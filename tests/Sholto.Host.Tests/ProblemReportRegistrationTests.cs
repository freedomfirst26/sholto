using Sholto.Data.Messaging;
using Sholto.Data.ProblemReports;
using Sholto.Host.Crash;
using Sholto.Host.Stacks;

namespace Sholto.Host.Tests;

/// <summary>The composed app handles the menu's command, and announces a crash of the last run only when there was one.</summary>
[Collection(ComposedAppCollection.Name)]
public class ProblemReportRegistrationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_crash_of_the_last_run_is_announced(bool crashed)
    {
        var app = Compose(new StartFacts("1.5.0", "Egl", new LastRun(crashed, [])));
        var heard = new Listener();

        ((IEventSubscriber)app.Sender).Subscribe<LastRunCrashed>(heard);

        Assert.Equal(crashed, heard.Heard);
    }

    // Not by sending it: that would write a report into the Downloads folder of whoever runs the tests.
    [Fact]
    public void The_save_command_has_its_handler() =>
        Assert.ThrowsAny<Exception>(() => ((ICommandRegistry)Compose(null).Sender).Register(new Nobody()));

    private AppStack Compose(StartFacts? start) => new AppStackFactory(
        new CrashLogLocator(Path.Combine(Path.GetTempPath(), "sholto-report-logs-" + Guid.NewGuid().ToString("N"))), start).Create();

    private sealed class Listener : IEventHandler<LastRunCrashed>
    {
        public bool Heard { get; private set; }

        public void Handle(in LastRunCrashed e) => Heard = true;
    }

    private sealed class Nobody : ICommandHandler<SaveProblemReport>
    {
        public void Handle(in SaveProblemReport command) { }
    }
}
