using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.SetLists;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>A set of four songs in memory, its rows, and the playing-set view model over a real bus. The test speaks for the
/// App's set player.</summary>
internal sealed class SetPlayRig : ICommandHandler<StartSetList>, ICommandHandler<StopSetList>, ICommandHandler<LoadNextSetSong>
{
    public SetPlayRig()
    {
        AvaloniaTestApp.EnsureStarted();
        var logs = new RecordingLogFactory();
        Bus.Register<StartSetList>(this);
        Bus.Register<StopSetList>(this);
        Bus.Register<LoadNextSetSong>(this);
        Sets = new MemorySetLists(Bus);
        Set = Planned(new DemoSet().With("Harbour Friday", JoinState.Ready, JoinState.Ready, JoinState.Ready), 152, 16);
        Sets.PutSilently(Set);
        Vm = new SetPlayViewModel(Bus, Bus, Bus, new ImmediateAppThread(), logs.Create("SetPlay"));
        Vm.Notice += Notices.Add;
        var theme = new ThemeStackFactory(logs).Build().Context;
        var overviews = new OverviewRig().Cache;
        Rows = Set.Songs.Select((place, i) =>
        {
            var row = new SetSongRowViewModel(place.EntryId, theme, overviews);
            row.Apply(place, i + 1, null);
            return row;
        }).ToArray();
        Vm.Changed += () => Vm.Mark(Set.Id, Rows);
    }

    public DataBus Bus { get; } = new(new ThrowingFailureSink());
    public MemorySetLists Sets { get; }
    public SetListDetail Set { get; }
    public SetPlayViewModel Vm { get; }
    public SetSongRowViewModel[] Rows { get; }
    public List<string> Notices { get; } = [];
    public List<ICommand> Sent { get; } = [];

    /// <summary>Song <paramref name="current"/> (from 0) is on deck 1 and the one after it on deck 2.</summary>
    public void Say(SetPlayStage stage, SetPlayReason why = SetPlayReason.None, int bars = 0, int current = 1) =>
        Bus.Publish(new SetPlayChanged(Set.Id, stage, why, Id(current), 0, Id(current + 1), 1, bars));

    public void SayOff(SetPlayReason why = SetPlayReason.None) =>
        Bus.Publish(new SetPlayChanged(Set.Id, SetPlayStage.Off, why, Guid.Empty, -1, Guid.Empty, -1, 0));

    public void Holds(int deck, string path) => Bus.Publish(new DeckContentChanged(deck,
        new DeckTrack(path, "", "", TimeSpan.FromSeconds(100)), DeckLoadState.Loaded, true, null));

    public void Frame(int deck, double position) => Bus.Publish(new DeckFrame(deck, position, position * 100, 1, false, false, -1));

    /// <summary>The same set with every join on these bars.</summary>
    public SetListDetail Planned(SetListDetail set, int fromBar, int toBar) => set with
    {
        Songs = set.Songs.Select(place => place with { ToNext = place.ToNext is { } join ? join with { FromBar = fromBar, ToBar = toBar } : null }).ToArray(),
    };

    public void Handle(in StartSetList command) => Sent.Add(command);

    public void Handle(in StopSetList command) => Sent.Add(command);

    public void Handle(in LoadNextSetSong command) => Sent.Add(command);

    private Guid Id(int song) => song < Set.Songs.Count ? Set.Songs[song].EntryId : Guid.Empty;
}
