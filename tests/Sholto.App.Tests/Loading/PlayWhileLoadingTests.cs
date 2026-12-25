using Sholto.App.Decks;
using Sholto.App.Decks.Readiness;
using Sholto.App.Library;
using Sholto.Data.Loading;

namespace Sholto.App.Tests.Loading;

/// <summary>PLAY pressed while a track is on its way: it is kept for that track, and dropped with it. The decoder is held by the test, so
/// a load lands when the test says.</summary>
public class PlayWhileLoadingTests
{
    private static readonly Track Alpha = LibrarySessionRig.Alpha;
    private static readonly Track Bravo = LibrarySessionRig.Bravo;
    private static readonly Track Charlie = LibrarySessionRig.Charlie;

    private readonly GatedAudioFileDecoder _decoder = new();
    private readonly TrackLoaderRig _rig;
    private readonly IDeckSession _deck;
    private readonly SpyTransport _transport;
    private readonly PlaybackRequests _playback;

    public PlayWhileLoadingTests()
    {
        _rig = new TrackLoaderRig(_decoder);
        _deck = _rig.Library.Deck1;
        _transport = (SpyTransport)_deck.Transport;
        _playback = new PlaybackRequests(new DeckPair(_deck, _rig.Library.Deck2));
    }

    private void Load(Track track)
    {
        _rig.Highlight(track);
        _rig.Loader.Handle(new LoadSelectedIntoDeck(0, TrackLoaderRig.Origin));
    }

    /// <summary>The track lands; returns once the deck has settled.</summary>
    private async Task LandAsync(Track track)
    {
        _decoder.Release(track.FilePath);
        await Eventually(() => _deck.Contents == DeckContents.Loaded && _deck.LoadedTrack == track);
        await Task.Delay(50);
    }

    private static async Task Eventually(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The condition never became true.");
            await Task.Delay(10);
        }
    }

    [Fact]
    public async Task On_an_empty_deck_the_track_starts_when_it_lands()
    {
        Load(Alpha);
        _playback.OnPlayPressed(0);
        Assert.True(_deck.PlayWaiting);
        Assert.False(_deck.Loading.IsPlaying);

        await LandAsync(Alpha);

        Assert.True(_deck.Loading.IsPlaying);
        Assert.True(_deck.IsPlaying);
        Assert.False(_deck.PlayWaiting);
    }

    [Fact]
    public async Task Over_a_stopped_track_the_old_one_never_starts_and_the_new_one_does()
    {
        Load(Alpha);
        await LandAsync(Alpha);
        Load(Bravo);

        _playback.OnPlayPressed(0);
        Assert.False(_deck.Loading.IsPlaying);
        Assert.Equal(0, _transport.TogglePlayCalls);
        Assert.True(_deck.PlayWaiting);

        await LandAsync(Bravo);
        Assert.True(_deck.IsPlaying);
    }

    [Fact]
    public async Task Pressed_again_it_is_cancelled()
    {
        Load(Alpha);
        _playback.OnPlayPressed(0);
        _playback.OnPlayPressed(0);
        Assert.False(_deck.PlayWaiting);

        await LandAsync(Alpha);

        Assert.False(_deck.Loading.IsPlaying);
    }

    [Fact]
    public async Task Loading_something_else_cancels_it()
    {
        Load(Alpha);
        _playback.OnPlayPressed(0);

        Load(Bravo);
        Assert.False(_deck.PlayWaiting);
        await LandAsync(Bravo);

        Assert.False(_deck.Loading.IsPlaying);
    }

    [Fact]
    public async Task Undoing_the_load_cancels_it()
    {
        Load(Alpha);
        await LandAsync(Alpha);
        Load(Bravo);
        _playback.OnPlayPressed(0);

        _rig.Loader.Handle(new UndoLastLoad(TrackLoaderRig.Origin));
        Assert.False(_deck.PlayWaiting);
        await LandAsync(Alpha);

        Assert.False(_deck.Loading.IsPlaying);
    }

    [Fact]
    public async Task On_a_track_still_playing_it_stops_that_one_and_the_new_one_does_not_start()
    {
        Load(Alpha);
        await LandAsync(Alpha);
        _transport.Play();
        _deck.BeginLoad(Bravo);

        _playback.OnPlayPressed(0);
        Assert.False(_deck.Loading.IsPlaying);
        Assert.False(_deck.PlayWaiting);

        _deck.LoadTrack(Bravo, Bravo.FilePath, []);
        Assert.False(_deck.Loading.IsPlaying);
    }

    [Fact]
    public async Task A_failed_load_cancels_it_and_leaves_the_old_track_stopped()
    {
        var rig = new TrackLoaderRig(new FakeAudioFileDecoder(new InvalidDataException("broken")) { FailsOnlyOn = Bravo.FilePath });
        var deck = rig.Library.Deck1;
        rig.Highlight(Alpha);
        rig.Loader.Handle(new LoadSelectedIntoDeck(0, TrackLoaderRig.Origin));
        await Eventually(() => deck.Contents == DeckContents.Loaded);
        deck.BeginLoad(Bravo);
        deck.TogglePlayWaiting();
        Assert.True(deck.PlayWaiting);

        deck.LoadFailed();

        Assert.False(deck.PlayWaiting);
        Assert.False(deck.Loading.IsPlaying);
    }
}
