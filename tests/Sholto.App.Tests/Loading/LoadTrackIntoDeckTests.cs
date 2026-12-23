using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests.Loading;

/// <summary><see cref="LoadTrackIntoDeck"/>: a library track named by its path loads like LOAD does, with the same guard
/// (unless told to replace) and the same undo, without using the highlighted row or the search pick.</summary>
public class LoadTrackIntoDeckTests
{
    private static readonly Origin From = TrackLoaderRig.Origin;
    private static readonly Track Alpha = LibrarySessionRig.Alpha;
    private static readonly Track Bravo = LibrarySessionRig.Bravo;

    private static TrackLoaderRig NewRig() => new(new FakeAudioFileDecoder());

    private static async Task Eventually(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The condition never became true.");
            await Task.Delay(10);
        }
    }

    private static RecordingHandler<T> Record<T>(TrackLoaderRig rig) where T : struct, IEvent
    {
        var handler = new RecordingHandler<T>();
        rig.Library.Bus.Subscribe(handler);
        return handler;
    }

    /// <summary>Deck 1 holds Alpha, loaded, and is playing.</summary>
    private static async Task<IDeckSession> PlayingAlphaAsync(TrackLoaderRig rig)
    {
        var deck = rig.Library.Deck1;
        // IsLoaded is the last thing LoadTrack raises; starting play before it would be undone by LoadTrack's own reset.
        var landed = false;
        deck.Changed += change => landed |= change == DeckChange.IsLoaded;
        rig.Loader.Handle(new LoadTrackIntoDeck(0, Alpha.FilePath, false, From));
        await Eventually(() => landed);
        ((SpyTransport)deck.Transport).Play();
        deck.SyncPlayPosition();
        Assert.True(deck.IsPlaying);
        return deck;
    }

    [Fact]
    public async Task A_library_path_loads_without_touching_selection_or_pick()
    {
        var rig = NewRig();
        var accepted = Record<LoadAccepted>(rig);

        rig.Loader.Handle(new LoadTrackIntoDeck(1, Bravo.FilePath, false, From));

        var e = Assert.Single(accepted.Received);
        Assert.Equal(1, e.Deck);
        Assert.Equal(Bravo.FilePath, e.FilePath);
        Assert.Null(rig.Library.Library.SelectedTrack);
        Assert.False(rig.Pick.Active);
        await Eventually(() => rig.Library.Deck2.LoadState == DeckLoadState.Loaded);
        Assert.Equal(Bravo.FilePath, rig.Library.Deck2.LoadedTrack?.FilePath);
        Assert.Null(rig.Library.Deck1.LoadedTrack);
    }

    [Fact]
    public void A_path_outside_the_library_fails_and_loads_nothing()
    {
        var rig = NewRig();
        var accepted = Record<LoadAccepted>(rig);
        var failed = Record<TrackLoadFailed>(rig);

        rig.Loader.Handle(new LoadTrackIntoDeck(1, "/elsewhere/x.flac", false, From));

        Assert.Equal([new TrackLoadFailed(1, "/elsewhere/x.flac", "x.flac")], failed.Received);
        Assert.Empty(accepted.Received);
        Assert.Null(rig.Library.Deck2.LoadedTrack);
    }

    [Fact]
    public async Task A_playing_deck_is_guarded()
    {
        var rig = NewRig();
        var deck = await PlayingAlphaAsync(rig);
        var accepted = Record<LoadAccepted>(rig);
        var pending = Record<LoadConfirmPending>(rig);

        rig.Loader.Handle(new LoadTrackIntoDeck(0, Bravo.FilePath, false, From));

        Assert.Empty(accepted.Received);
        Assert.True(pending.Received.Last().Pending);
        Assert.Equal(Alpha.FilePath, deck.LoadedTrack?.FilePath);
        Assert.True(deck.IsPlaying);
    }

    [Fact]
    public async Task ReplacePlaying_skips_the_guard()
    {
        var rig = NewRig();
        var deck = await PlayingAlphaAsync(rig);
        var accepted = Record<LoadAccepted>(rig);
        var pending = Record<LoadConfirmPending>(rig);

        rig.Loader.Handle(new LoadTrackIntoDeck(0, Bravo.FilePath, true, From));

        Assert.Equal(Bravo.FilePath, Assert.Single(accepted.Received).FilePath);
        Assert.Empty(pending.Received);
        Assert.Equal(Bravo.FilePath, deck.LoadedTrack?.FilePath);
    }

    [Fact]
    public async Task The_load_can_be_undone()
    {
        var rig = NewRig();
        var deck = rig.Library.Deck1;
        rig.Loader.Handle(new LoadTrackIntoDeck(0, Bravo.FilePath, false, From));
        await Eventually(() => deck.LoadState == DeckLoadState.Loaded);

        rig.Loader.Handle(new UndoLastLoad(From));

        Assert.Equal(DeckLoadState.Idle, deck.LoadState);
        Assert.Null(deck.LoadedTrack);
    }
}
