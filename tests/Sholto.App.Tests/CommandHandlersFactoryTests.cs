using Sholto.App.Tests.Decks;
using Sholto.App.Tests.Performance;
using Sholto.App.Tests.SetLists;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Decks;
using Sholto.Data.Folders;
using Sholto.Data.Messaging;
using Sholto.Data.Recording;
using Sholto.Data.Timing;
using Sholto.Data.Tutorial;
using Sholto.App.Commands;
using Sholto.App.Glance;
using Sholto.App.Mixer;
using Xunit;

namespace Sholto.App.Tests;

public class CommandHandlersFactoryTests
{
    private static (RecordingCommandRegistry Registry, DataBus Bus) RegisterAll(bool rekordboxImport = true, bool setLists = true)
    {
        var rig = new PerformanceRig(rekordboxImport: rekordboxImport, setLists: setLists);
        var bus = new DataBus(new ThrowingFailureSink());
        var cue = new CueRouting(rig.Core.Decks, new RecordingMasterCueOutput(), bus);
        var registry = new RecordingCommandRegistry();

        new CommandHandlersFactory(new ImmediateAppThread(), bus, new Sholto.App.Lifecycle.NullHintCounter(), Microsoft.Extensions.Options.Options.Create(new GlanceOptions()), new RecordingLogFactory(),
            Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.BeatJumpOptions()),
            new Sholto.App.Recording.NullMixRecording()).Register(
            registry, bus, rig.Core, cue, new InspectMode(bus), rig.Platter, new Sholto.App.Lifecycle.NullAppLifecycle(), transition: null,
            setPlayer: setLists ? new IdleSetPlayer() : null);
        // BEAT SYNC is registered by the host's input stack (it needs the performance stack's magnet), not by the factory above.
        registry.Register<SyncDeck>(new F9FakeMagnetSnap());
        // So is the chosen BPM, for the same reason (InputStackRegistrationTests in Sholto.Host.Tests covers the real one).
        registry.Register<SetTempoBpm>(new Sholto.App.Performance.SetTempoBpmHandler(rig.Core.Decks, new F9FakeMagnetSnap()));
        // Tour progress is saved by the App's progress store, which the host registers on the bus, not the factory above.
        registry.Register<SaveTutorialProgress>(new NullTutorialProgressSaver());
        // The recording folder is chosen through the App's recording folder, which the host registers on the bus, not the factory above.
        registry.Register<SetMixRecordingFolder>(new IgnoredMixRecordingFolder());
        // The AI assistant switch is the host's own, registered beside it (AssistantAccessRegistrationTests in Sholto.Host.Tests).
        registry.Register<Sholto.Data.Assistant.SetAssistantAccess>(new IgnoredAssistantAccess());
        // The sound engine switch is the host's too.
        registry.Register<Sholto.Data.Health.SetRustSoundEngine>(new IgnoredSoundEngine());
        // Problem reports are written by the App's handler, which the host registers on the bus with the logs folder (ProblemReportRegistrationTests in Sholto.Host.Tests).
        registry.Register<Sholto.Data.ProblemReports.SaveProblemReport>(new Sholto.App.ProblemReports.ProblemReportHandler(
            new ProblemReports.ScriptedReportWriter(), bus, new ImmediateAppThread(), new RecordingLogFactory()));
        // The phrase transition's command exists before its handler (plan Task 1 vs Task 9, which registers it in the input stack).
        registry.Register<Sholto.Data.Transitions.QueueTransition>(new PendingTransitionHandler());
        // Its settings too: the host registers them with the queue command, from the performance stack.
        registry.Register<Sholto.Data.Transitions.ChangeTransitionSettings>(new Sholto.App.Transitions.ChangeTransitionSettingsCommandHandler(
            new Sholto.App.Transitions.TransitionSettingsStore(new Sholto.App.Transitions.TransitionSettingsFactory(
                Microsoft.Extensions.Options.Options.Create(new Sholto.App.Transitions.TransitionOptions())), bus)));
        return (registry, bus);
    }

    [Fact]
    public async Task The_folder_commands_and_the_folder_check_are_registered_on_the_lifecycles_folders()
    {
        var (registry, bus) = RegisterAll();

        Assert.Contains(typeof(ChooseFolders), registry.Registered);
        Assert.Contains(typeof(ChangeFolders), registry.Registered);
        // The query is answered (an unregistered query throws).
        await bus.Ask<CheckFolders, Task<FolderCheckResult>>(new CheckFolders(null, null));
    }

    [Fact]
    public void Every_command_in_the_data_layer_gets_exactly_one_handler()
    {
        var (registry, _) = RegisterAll();

        var commands = typeof(ICommand).Assembly.GetTypes()
            .Where(t => t.IsValueType && typeof(ICommand).IsAssignableFrom(t))
            .ToHashSet();
        Assert.Equal(119, commands.Count);
        Assert.Equal(commands, registry.Registered);
    }

    [Fact]
    public void With_the_rekordbox_import_off_its_command_has_no_handler_and_every_other_one_does()
    {
        var (on, _) = RegisterAll();
        var (off, _) = RegisterAll(rekordboxImport: false);

        Assert.Equal([typeof(Sholto.Data.RekordboxImport.ImportRekordboxLibrary)], on.Registered.Except(off.Registered));
        Assert.Empty(off.Registered.Except(on.Registered));
    }

    [Fact]
    public void With_the_rekordbox_import_off_the_core_builds_no_import()
    {
        Assert.Null(new HeadlessCore(rekordboxImport: false).Core.RekordboxImport);
        Assert.NotNull(new HeadlessCore().Core.RekordboxImport);
    }

    [Fact]
    public void Every_command_carries_an_origin_and_a_deck()
    {
        var commands = typeof(ICommand).Assembly.GetTypes()
            .Where(t => t.IsValueType && typeof(ICommand).IsAssignableFrom(t));
        Assert.All(commands, t => Assert.True(typeof(IHasOrigin).IsAssignableFrom(t), t.Name));
    }
}
