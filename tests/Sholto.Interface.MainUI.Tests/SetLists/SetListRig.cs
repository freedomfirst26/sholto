using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.Library;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.SetLists;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>A set list view model on a real bus, with sets in memory behind it and an immediate app thread.</summary>
internal sealed class SetListRig
{
    public SetListRig()
    {
        AvaloniaTestApp.EnsureStarted();
        Sets = new MemorySetLists(Bus);
        OnDecks = new SetJoinOnDecks(Bus);
        var ratings = new RatingClickConfirm(Bus, new FakeFrameClock(), Options.Create(new RatingClickOptions()));
        var themes = new ThemeStackFactory(new RecordingLogFactory()).Build();
        Vm = new SetListViewModelFactory(Bus, Bus, Bus, new ImmediateAppThread(), themes.Context, new RecordingLogFactory(), onDecks: OnDecks)
            .Create(new TrackListViewModel(Bus, Bus, ratings));
        Vm.Notice += Notices.Add;
    }

    public DataBus Bus { get; } = new(new ThrowingFailureSink());
    public MemorySetLists Sets { get; }
    public SetListViewModel Vm { get; }
    public SetJoinOnDecks OnDecks { get; }
    public List<string> Notices { get; } = [];
    public DemoSet Demo { get; } = new();

    public string[] Titles => Vm.Rows.Select(row => row.Title).ToArray();

    /// <summary>The library's database is up: the view model asks for the sets.</summary>
    public void Attach() => Bus.Publish(new LibraryDatabaseAttached(true));

    /// <summary>A set of this many songs is stored, open and shown.</summary>
    public SetListDetail Open(int songs)
    {
        var set = Demo.With("Harbour Friday", Enumerable.Repeat(JoinState.Ready, songs - 1).ToArray());
        Sets.PutSilently(set);
        Attach();
        Vm.IsShown = true;
        return set;
    }
}
