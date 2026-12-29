using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>Which join of the set on screen the two decks hold.</summary>
public class SetJoinOnDecksTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly SetJoinOnDecks _onDecks;
    private readonly SetListDetail _set = new DemoSet().With("Harbour Friday", JoinState.Ready, JoinState.Unplanned, JoinState.TempoTooFar);

    public SetJoinOnDecksTests() => _onDecks = new SetJoinOnDecks(_bus);

    [Theory]
    [InlineData(1, 2, 0, 1)]   // neighbours
    [InlineData(2, 1, 1, 0)]   // the other way round: deck 2 goes out
    [InlineData(4, 3, 1, 0)]   // too far apart in tempo is still planned
    public void Two_neighbours_on_the_decks_show_their_join(int deck1, int deck2, int from, int to)
    {
        Load(deck1, deck2);
        _onDecks.Show(_set);

        Assert.Equal(new SetJoinAhead(from, to, 0, 0, 16), _onDecks.Join);
    }

    [Theory]
    [InlineData(1, 3)]   // not neighbours
    [InlineData(2, 3)]   // nothing planned between them
    [InlineData(1, 1)]
    [InlineData(1, 9)]   // not in the set
    public void Any_other_two_songs_show_nothing(int deck1, int deck2)
    {
        _onDecks.Show(_set);
        Load(deck1, deck2);

        Assert.Null(_onDecks.Join);
    }

    [Fact]
    public void It_goes_with_the_song_or_with_the_set()
    {
        var changes = 0;
        _onDecks.Changed += () => changes++;
        _onDecks.Show(_set);
        Load(1, 2);
        Assert.NotNull(_onDecks.Join);

        _bus.Publish(new DeckContentChanged(1, null, DeckLoadState.Idle, false, null));
        Assert.Null(_onDecks.Join);

        Load(1, 2);
        _onDecks.Show(null);
        Assert.Null(_onDecks.Join);
        Assert.Equal(4, changes);
    }

    [Fact]
    public void The_view_shows_it_only_while_the_set_is_on_screen()
    {
        var rig = new SetListRig();
        var set = rig.Open(3);
        rig.Bus.Publish(Holds(0, 1));
        rig.Bus.Publish(Holds(1, 2));

        Assert.NotNull(rig.OnDecks.Join);
        rig.Vm.IsShown = false;
        Assert.Null(rig.OnDecks.Join);
        rig.Vm.IsShown = true;
        Assert.Equal(set.Songs[0].ToNext!.LengthBars, rig.OnDecks.Join!.Value.LengthBars);
    }

    private void Load(int deck1, int deck2)
    {
        _bus.Publish(Holds(0, deck1));
        _bus.Publish(Holds(1, deck2));
    }

    private DeckContentChanged Holds(int deck, int song) => new(deck,
        new DeckTrack($"/music/song{song}.mp3", "", "", TimeSpan.FromSeconds(100)), DeckLoadState.Loaded, true, null);
}
