using Sholto.App.Analysis.Processing;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.Data.Analysis;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Library;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Loading;

/// <summary>Loading the track a deck already holds leaves that deck alone, whichever way the load comes in; every other load
/// still loads.</summary>
public class SameTrackLoadTests
{
    private static readonly Origin From = TrackLoaderRig.Origin;
    private static readonly Origin Controller = new(InterfaceIds.Controller, "deck.load", "press", 0);
    private static readonly Track Alpha = LibrarySessionRig.Alpha;
    private static readonly Track Bravo = LibrarySessionRig.Bravo;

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

    private static TrackLoaderRig NewRig() => new(new FakeAudioFileDecoder());

    private static void Load(TrackLoaderRig rig, Track track, int deck = 0) =>
        rig.Loader.Handle(new LoadTrackIntoDeck(deck, track.FilePath, false, From));

    private static async Task<IDeckSession> LoadedAsync(TrackLoaderRig rig, Track track)
    {
        var deck = rig.Library.Deck1;
        // IsLoaded is the last thing LoadTrack raises; starting play before it would be undone by LoadTrack's own reset.
        var landed = false;
        deck.Changed += change => landed |= change == DeckChange.IsLoaded;
        Load(rig, track);
        await Eventually(() => landed);
        return deck;
    }

    private static async Task<IDeckSession> PlayingAlphaAsync(TrackLoaderRig rig)
    {
        var deck = await LoadedAsync(rig, Alpha);
        ((ScriptedPlayhead)deck.Playhead).PlayPosition = 0.4;
        ((SpyTransport)deck.Transport).Play();
        deck.SyncPlayPosition();
        Assert.True(deck.IsPlaying);
        return deck;
    }

    /// <summary>Runs <paramref name="press"/> and checks the deck saw nothing at all: no change, no load, no prompt.</summary>
    private static void AssertLeftAlone(TrackLoaderRig rig, Action press)
    {
        var deck = rig.Library.Deck1;
        var changes = new List<DeckChange>();
        deck.Changed += changes.Add;
        var accepted = Record<LoadAccepted>(rig);
        var pending = Record<LoadConfirmPending>(rig);
        var already = Record<TrackAlreadyOnDeck>(rig);
        var raised = 0;
        rig.Loader.Accepted += (_, _) => raised++;
        var position = deck.PlayPosition;
        var playing = deck.IsPlaying;

        press();

        Assert.Empty(changes);
        Assert.Empty(accepted.Received);
        Assert.Equal(0, raised);
        Assert.DoesNotContain(pending.Received, p => p.Pending);
        Assert.Equal([new TrackAlreadyOnDeck(0, Alpha.FilePath)], already.Received);
        Assert.Equal(Alpha, deck.LoadedTrack);
        Assert.Equal(position, deck.PlayPosition);
        Assert.Equal(playing, deck.IsPlaying);
    }

    [Theory]
    [InlineData(InterfaceIds.Controller)]
    [InlineData(InterfaceIds.Keyboard)]
    [InlineData(InterfaceIds.MainUI)]
    public async Task LOAD_of_the_highlighted_track_already_on_the_deck_leaves_it_alone(string interfaceId)
    {
        var rig = NewRig();
        await LoadedAsync(rig, Alpha);
        rig.Highlight(Alpha);

        AssertLeftAlone(rig, () => rig.Loader.Handle(new LoadSelectedIntoDeck(0, new Origin(interfaceId, "deck.load", "press", 0))));

        Assert.Single(rig.Decoder.Decoded);
    }

    [Fact]
    public async Task A_search_pick_already_on_the_deck_leaves_it_alone()
    {
        var rig = NewRig();
        await LoadedAsync(rig, Alpha);
        rig.Highlight(Bravo);
        rig.Pick.Handle(new SetSearchPick(true, Alpha.FilePath, From));

        AssertLeftAlone(rig, () => rig.Loader.Handle(new LoadSelectedIntoDeck(0, From)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_playing_deck_keeps_playing_with_no_prompt(bool replacePlaying)
    {
        var rig = NewRig();
        await PlayingAlphaAsync(rig);

        AssertLeftAlone(rig, () => rig.Loader.Handle(new LoadTrackIntoDeck(0, Alpha.FilePath, replacePlaying, From)));
    }

    [Fact]
    public async Task A_playing_deck_ignores_the_controllers_LOAD_of_its_own_track()
    {
        var rig = NewRig();
        await PlayingAlphaAsync(rig);
        rig.Highlight(Alpha);

        AssertLeftAlone(rig, () => rig.Loader.Handle(new LoadSelectedIntoDeck(0, Controller)));
    }

    [Fact]
    public async Task A_deck_still_loading_the_track_decodes_it_once()
    {
        var gated = new GatedAudioFileDecoder();
        var rig = new TrackLoaderRig(gated);
        var deck = rig.Library.Deck1;
        Load(rig, Alpha);
        Assert.Equal(DeckLoadState.Loading, deck.LoadState);

        AssertLeftAlone(rig, () => Load(rig, Alpha));

        gated.Release(Alpha.FilePath);
        await Eventually(() => deck.LoadState == DeckLoadState.Loaded);
        Assert.Equal(1, gated.DecodesOf(Alpha.FilePath));
    }

    [Fact]
    public async Task A_failed_load_can_be_retried()
    {
        var decoder = new FakeAudioFileDecoder(new InvalidOperationException("bad file"));
        var rig = new TrackLoaderRig(decoder);
        Load(rig, Alpha);
        await Eventually(() => rig.Library.Deck1.LoadState == DeckLoadState.Failed);

        Load(rig, Alpha);

        await Eventually(() => decoder.Decoded.Count == 2);
    }

    [Fact]
    public async Task An_emptied_deck_loads_the_track_again()
    {
        var rig = NewRig();
        var deck = await LoadedAsync(rig, Alpha);
        rig.Loader.Handle(new UndoLastLoad(From));
        Assert.Null(deck.LoadedTrack);

        Load(rig, Alpha);

        Assert.Equal(Alpha, deck.LoadedTrack);
        await Eventually(() => deck.LoadState == DeckLoadState.Loaded);
    }

    [Fact]
    public async Task A_load_that_asks_to_reload_loads_the_track_again()
    {
        var rig = NewRig();
        await LoadedAsync(rig, Alpha);
        var accepted = Record<LoadAccepted>(rig);
        var already = Record<TrackAlreadyOnDeck>(rig);

        rig.Loader.Handle(new LoadTrackIntoDeck(0, Alpha.FilePath, false, From, Reload: true));

        Assert.Single(accepted.Received);
        Assert.Empty(already.Received);
        await Eventually(() => rig.Decoder.Decoded.Count == 2);
    }

    /// <summary>Reload says which copy, not that a playing deck may be cut.</summary>
    [Fact]
    public async Task A_reload_onto_a_playing_deck_still_asks_first()
    {
        var rig = NewRig();
        await PlayingAlphaAsync(rig);
        var pending = Record<LoadConfirmPending>(rig);

        rig.Loader.Handle(new LoadTrackIntoDeck(0, Alpha.FilePath, false, From, Reload: true));

        Assert.True(Assert.Single(pending.Received).Pending);
        Assert.True(rig.Library.Deck1.IsPlaying);
    }

    [Fact]
    public async Task The_other_deck_still_loads_the_track()
    {
        var rig = NewRig();
        await LoadedAsync(rig, Alpha);
        var accepted = Record<LoadAccepted>(rig);

        Load(rig, Alpha, deck: 1);

        Assert.Equal(1, Assert.Single(accepted.Received).Deck);
        await Eventually(() => rig.Library.Deck2.LoadState == DeckLoadState.Loaded);
        Assert.Equal(Alpha, rig.Library.Deck2.LoadedTrack);
    }

    [Theory]
    [InlineData(9.9, true)]
    [InlineData(10.1, false)]
    public async Task The_undo_of_the_load_before_survives_with_its_window_unchanged(double secondsAfterTheLoad, bool undone)
    {
        var rig = NewRig();
        await LoadedAsync(rig, Bravo);
        var deck = await LoadedAsync(rig, Alpha);
        rig.Clock.Now += TimeSpan.FromSeconds(5);

        Load(rig, Alpha);

        rig.Clock.Now += TimeSpan.FromSeconds(secondsAfterTheLoad - 5);
        rig.Loader.Handle(new UndoLastLoad(From));
        Assert.Equal(undone ? Bravo : Alpha, deck.LoadedTrack);
    }

    /// <summary>Asking for the playing track means keep it: the warning goes, and the other track must be asked for afresh.</summary>
    [Fact]
    public async Task It_drops_a_warning_waiting_to_replace_that_deck()
    {
        var rig = NewRig();
        var deck = await PlayingAlphaAsync(rig);
        var pending = Record<LoadConfirmPending>(rig);
        Load(rig, Bravo);

        Load(rig, Alpha);
        Assert.Equal([true, false], pending.Received.Select(p => p.Pending));

        Load(rig, Bravo);
        Assert.Equal([true, false, true], pending.Received.Select(p => p.Pending));
        Assert.Equal(Alpha, deck.LoadedTrack);
        Assert.True(deck.IsPlaying);
    }

    [Fact]
    public async Task It_leaves_a_warning_about_the_other_deck_waiting()
    {
        var rig = NewRig();
        await PlayingAlphaAsync(rig);
        Load(rig, Bravo, deck: 1);
        var pending = Record<LoadConfirmPending>(rig);
        Load(rig, Bravo);

        Load(rig, Bravo, deck: 1);

        Assert.True(Assert.Single(pending.Received).Pending);
    }

    // ---- A repeat load as a refresh ---------------------------------------------------------------

    private static async Task ReanalyseAlphaAsync(TrackLoaderRig rig)
    {
        rig.Highlight(Alpha);
        rig.Loader.Handle(new ReanalyzeSelected(From));
        await Eventually(() => rig.Library.Row(Alpha).Bpm == 126.5);
    }

    [Fact]
    public async Task After_a_reanalysis_one_load_onto_the_stopped_deck_picks_up_the_new_beats()
    {
        var rig = new TrackLoaderRig(new FakeAudioFileDecoder(), new FakeAnalysisProvider(bpm: 126.5));
        await LoadedAsync(rig, Alpha);
        await ReanalyseAlphaAsync(rig);
        var accepted = Record<LoadAccepted>(rig);

        await LoadedAsync(rig, Alpha);
        Assert.Single(accepted.Received);

        AssertLeftAlone(rig, () => Load(rig, Alpha));
    }

    [Fact]
    public async Task After_a_reanalysis_a_playing_deck_is_still_left_alone()
    {
        var rig = new TrackLoaderRig(new FakeAudioFileDecoder(), new FakeAnalysisProvider(bpm: 126.5));
        await PlayingAlphaAsync(rig);
        await ReanalyseAlphaAsync(rig);

        AssertLeftAlone(rig, () => Load(rig, Alpha));
    }

    /// <summary>The failure message tells the DJ to load the track again.</summary>
    [Fact]
    public async Task A_track_whose_beat_analysis_failed_loads_again()
    {
        var rig = NewRig();
        await LoadedAsync(rig, Alpha);
        Assert.False(rig.Library.Deck1.HasAnalysis);
        rig.Library.Reporter.Failed(Alpha.FilePath, AnalysisSteps.Beats, "no beat model");
        var accepted = Record<LoadAccepted>(rig);

        Load(rig, Alpha);

        Assert.Single(accepted.Received);
    }
}
