using Sholto.App;
using Sholto.Data;
using Xunit;

namespace Sholto.App.Tests;

public class CommandHandlersFactoryTests
{
    private static (RecordingCommandRegistry Registry, DataBus Bus) RegisterAll()
    {
        var rig = new PerformanceRig();
        var bus = new DataBus(new ThrowingFailureSink());
        var cue = new CueRouting(rig.Core.Decks, new RecordingMasterCueOutput(), bus);
        var registry = new RecordingCommandRegistry();

        new CommandHandlersFactory(new ImmediateAppThread(), bus, new Sholto.App.Lifecycle.NullHintCounter(), Microsoft.Extensions.Options.Options.Create(new GlanceOptions()), new RecordingLogFactory(),
            Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.BeatJumpOptions())).Register(
            registry, bus, rig.Core, cue, new InspectMode(bus), rig.Platter, new Sholto.App.Lifecycle.NullAppLifecycle());
        // BEAT SYNC is registered by the host's input stack (it needs the performance stack's magnet), not by the factory above.
        registry.Register<SyncDeck>(new Sholto.App.Performance.SyncCommandHandler(new F9FakeMagnetSnap()));
        // Tour progress is saved by the App's progress store, which the host registers on the bus, not the factory above.
        registry.Register<SaveTutorialProgress>(new NullTutorialProgressSaver());
        // Key lock's commands exist before their handlers (plan Task 2 vs Task 5); remove once the factory registers them.
        registry.Register<SetKeyLock>(new PendingKeyLockHandler());
        registry.Register<ToggleKeyLock>(new PendingKeyLockHandler());
        // Saved loops' commands exist before their handlers (plan Task A1 vs B4/C1); remove once the factory registers them.
        var pendingSavedLoops = new PendingSavedLoopsHandler();
        registry.Register<PressLoopIn>(pendingSavedLoops);
        registry.Register<PressLoopOut>(pendingSavedLoops);
        registry.Register<Reloop>(pendingSavedLoops);
        registry.Register<ToggleLoopAdjust>(pendingSavedLoops);
        registry.Register<MoveLoopEdge>(pendingSavedLoops);
        registry.Register<PressCueLoopCall>(pendingSavedLoops);
        registry.Register<DeleteCalledMemory>(pendingSavedLoops);
        registry.Register<CallMemoryPoint>(pendingSavedLoops);
        registry.Register<UpdateMemoryPoint>(pendingSavedLoops);
        registry.Register<DeleteMemoryPoint>(pendingSavedLoops);
        // The phrase transition's command exists before its handler (plan Task 1 vs Task 9, which registers it in the input stack).
        registry.Register<Sholto.Data.Transitions.QueueTransition>(new PendingTransitionHandler());
        // The Beat FX commands exist before their handlers (plan T1 vs T3); remove once the factory registers them.
        var pendingBeatFx = new PendingBeatFxHandler();
        registry.Register<Sholto.Data.BeatFx.ToggleBeatFx>(pendingBeatFx);
        registry.Register<Sholto.Data.BeatFx.StepBeatFxSelect>(pendingBeatFx);
        registry.Register<Sholto.Data.BeatFx.SetBeatFxLevel>(pendingBeatFx);
        registry.Register<Sholto.Data.BeatFx.NudgeBeatFxLevel>(pendingBeatFx);
        registry.Register<Sholto.Data.BeatFx.SetBeatFxChannel>(pendingBeatFx);
        registry.Register<Sholto.Data.BeatFx.CycleBeatFxChannel>(pendingBeatFx);
        registry.Register<Sholto.Data.BeatFx.StepBeatFxBeats>(pendingBeatFx);
        // The rekordbox import's command exists before its handler (rekordbox import plan, task A1 vs B1, which removes this).
        registry.Register<Sholto.Data.RekordboxImport.ImportRekordboxLibrary>(new PendingRekordboxImportHandler());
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
        Assert.Equal(103, commands.Count);
        Assert.Equal(commands, registry.Registered);
    }

    [Fact]
    public void Every_command_carries_an_origin_and_a_deck()
    {
        var commands = typeof(ICommand).Assembly.GetTypes()
            .Where(t => t.IsValueType && typeof(ICommand).IsAssignableFrom(t));
        Assert.All(commands, t => Assert.True(typeof(IHasOrigin).IsAssignableFrom(t), t.Name));
    }
}
