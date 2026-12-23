using Microsoft.Extensions.Options;
using Sholto.App.Commands;
using Sholto.App.Glance;
using Sholto.App.Lifecycle;
using Sholto.App.Mixer;
using Sholto.App.Tests.Performance;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Xunit;

namespace Sholto.App.Tests.SetLists;

/// <summary>What the set list switch decides: off, nothing is built or handled; on, every command and query is answered.</summary>
public class SetListRegistrationTests
{
    private readonly Origin _origin = new("test", "test", "test");

    [Fact]
    public void Switched_off_there_is_no_stack_and_nothing_handles_a_set_list_command()
    {
        var (rig, registry, _) = Register(setLists: false);

        Assert.Null(rig.Core.SetLists);
        Assert.DoesNotContain(registry.Registered, command => command.Namespace == typeof(SaveSetList).Namespace);
    }

    [Fact]
    public void Switched_on_without_a_player_a_set_can_be_built_but_not_played()
    {
        var (_, registry, _) = Register(setLists: true);

        Assert.Equal(
            new HashSet<Type> { typeof(SaveSetList), typeof(SetJoins), typeof(DeleteSetList), typeof(AnalyzeSongs), typeof(CancelSongAnalysis) },
            registry.Registered.Where(command => command.Namespace == typeof(SaveSetList).Namespace).ToHashSet());
    }

    [Fact]
    public void Every_write_is_answered_not_ready_with_its_own_request_id()
    {
        var core = new HeadlessCore(setLists: true);
        var answers = new List<SetListWriteFinished>();
        core.Bus.Subscribe(new ActionEventHandler<SetListWriteFinished>(answers.Add));
        var commands = core.Core.SetLists!.Commands;
        Guid save = Guid.NewGuid(), join = Guid.NewGuid(), delete = Guid.NewGuid();

        commands.Handle(new SaveSetList(save, Guid.Empty, 0, "Harbour Friday", [], _origin));
        commands.Handle(new SetJoins(join, Guid.NewGuid(), 1, [], _origin));
        commands.Handle(new DeleteSetList(delete, Guid.NewGuid(), 1, _origin));

        Assert.Equal([save, join, delete], answers.Select(answer => answer.RequestId));
        Assert.All(answers, answer => Assert.Equal(SetListWriteResult.NotReady, answer.Result));
    }

    [Fact]
    public async Task Every_query_is_answered()
    {
        var (_, _, bus) = Register(setLists: true);

        Assert.Empty(await bus.Ask<GetSetLists, Task<IReadOnlyList<SetListSummary>>>(new GetSetLists()));
        Assert.Null(await bus.Ask<GetSetList, Task<SetListDetail?>>(new GetSetList(Guid.NewGuid())));
        Assert.Empty(await bus.Ask<GetSongProfiles, Task<IReadOnlyList<SongProfile>>>(new GetSongProfiles([])));
        Assert.Null(await bus.Ask<GetSongOverview, Task<SongOverview?>>(new GetSongOverview(Guid.NewGuid(), 100)));
    }

    private (PerformanceRig Rig, RecordingCommandRegistry Registry, DataBus Bus) Register(bool setLists)
    {
        var rig = new PerformanceRig(setLists: setLists);
        var bus = new DataBus(new ThrowingFailureSink());
        var registry = new RecordingCommandRegistry();
        new CommandHandlersFactory(new ImmediateAppThread(), bus, new NullHintCounter(), Options.Create(new GlanceOptions()), new RecordingLogFactory(),
            Options.Create(new Sholto.App.Decks.BeatJumpOptions()), new Sholto.App.Recording.NullMixRecording(),
            new Sholto.App.Audio.BeatFx.BeatFxCatalog(), Options.Create(new Sholto.App.BeatFx.BeatFxOptions())).Register(
            registry, bus, rig.Core, new CueRouting(rig.Core.Decks, new RecordingMasterCueOutput(), bus), new InspectMode(bus),
            rig.Platter, new NullAppLifecycle(), transition: null, setPlayer: null);
        return (rig, registry, bus);
    }
}
