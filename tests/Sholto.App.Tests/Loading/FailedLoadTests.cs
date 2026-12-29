using Sholto.App.Decks;
using Sholto.App.Decks.Readiness;
using Sholto.App.Library;
using Sholto.Data.Loading;

namespace Sholto.App.Tests.Loading;

/// <summary>A track that cannot be decoded: the deck is the old track's again, or holds nothing but the failed title. Never half of each.</summary>
public class FailedLoadTests
{
    private static readonly Track Alpha = LibrarySessionRig.Alpha;
    private static readonly Track Bravo = LibrarySessionRig.Bravo;

    private readonly TrackLoaderRig _rig = new(
        new FakeAudioFileDecoder(new InvalidDataException("broken")) { FailsOnlyOn = Bravo.FilePath });
    private readonly RecordingHandler<TrackLoadFailed> _failures = new();
    private readonly IDeckSession _deck;

    public FailedLoadTests()
    {
        _deck = _rig.Library.Deck1;
        _rig.Library.Bus.Subscribe(_failures);
    }

    private void Load(Track track)
    {
        _rig.Highlight(track);
        _rig.Loader.Handle(new LoadSelectedIntoDeck(0, TrackLoaderRig.Origin));
    }

    private async Task LoadAlphaThenFailBravoAsync()
    {
        Load(Alpha);
        await Eventually(() => _deck.LoadState == DeckLoadState.Loaded);
        await Task.Delay(50);
        Load(Bravo);
        await Eventually(() => _failures.Received.Count == 1);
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
    public async Task Over_a_loaded_track_the_deck_is_that_tracks_again()
    {
        await LoadAlphaThenFailBravoAsync();

        Assert.Equal(Alpha, _deck.LoadedTrack);
        Assert.Equal(DeckLoadState.Loaded, _deck.LoadState);
        Assert.True(_deck.IsLoaded);
        Assert.Equal(new TrackLoadFailed(0, Bravo.FilePath, Bravo.Title), _failures.Received[0]);
    }

    [Fact]
    public async Task Undo_afterwards_does_nothing_because_nothing_was_loaded()
    {
        await LoadAlphaThenFailBravoAsync();

        _rig.Loader.Handle(new UndoLastLoad(TrackLoaderRig.Origin));

        Assert.Equal(Alpha, _deck.LoadedTrack);
        Assert.Equal(DeckLoadState.Loaded, _deck.LoadState);
        Assert.Equal(1, _rig.Decoder.Decoded.Count(path => path == Alpha.FilePath));
    }

    [Fact]
    public async Task On_an_empty_deck_only_the_failed_title_stays()
    {
        Load(Bravo);
        await Eventually(() => _failures.Received.Count == 1);

        Assert.Equal(DeckContents.Failed, _deck.Contents);
        Assert.Equal(Bravo, _deck.LoadedTrack);
        Assert.False(_deck.IsLoaded);
        Assert.False(_deck.Loading.IsLoaded);
    }
}
