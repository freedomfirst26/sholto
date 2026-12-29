using Sholto.App.Decks.Readiness;
using Sholto.App.Library;
using Sholto.Data.Loading;

namespace Sholto.App.Tests.Decks.Readiness;

/// <summary>The moves between the states of what a deck holds.</summary>
public class DeckHoldingTests
{
    private static readonly Track A = new("/a", "A", "", TimeSpan.Zero);
    private static readonly Track B = new("/b", "B", "", TimeSpan.Zero);
    private static readonly Track C = new("/c", "C", "", TimeSpan.Zero);

    private readonly DeckHolding _holding = new();

    private void Expect(DeckContents contents, Track? track, DeckLoadState told)
    {
        Assert.Equal(contents, _holding.Contents);
        Assert.Equal(track, _holding.Track);
        Assert.Equal(told, _holding.LoadState);
    }

    [Fact]
    public void Onto_an_empty_deck_and_off_again()
    {
        Expect(DeckContents.Empty, null, DeckLoadState.Idle);
        _holding.Begin(A, overOld: false, 1);
        Expect(DeckContents.Loading, A, DeckLoadState.Loading);
        _holding.Land(A);
        Expect(DeckContents.Loaded, A, DeckLoadState.Loaded);
        _holding.Clear();
        Expect(DeckContents.Empty, null, DeckLoadState.Idle);
    }

    [Fact]
    public void A_failure_with_nothing_there_before_keeps_the_title()
    {
        _holding.Begin(A, overOld: false, 1);
        _holding.Fail();
        Expect(DeckContents.Failed, A, DeckLoadState.Failed);

        _holding.Begin(B, overOld: false, 1);
        Expect(DeckContents.Loading, B, DeckLoadState.Loading);
    }

    [Fact]
    public void A_failure_over_an_old_track_gives_it_back_with_its_half_or_double_time()
    {
        _holding.Begin(A, overOld: false, 1);
        _holding.Land(A);
        _holding.Begin(B, overOld: true, bpmMultiplier: 0.5);
        Expect(DeckContents.LoadingOverOld, B, DeckLoadState.Loading);

        Assert.Equal(0.5, _holding.GiveBack());

        Expect(DeckContents.Loaded, A, DeckLoadState.Loaded);
    }

    [Fact]
    public void A_second_load_before_the_first_landed_is_still_over_the_track_in_the_player()
    {
        _holding.Begin(A, overOld: false, 1);
        _holding.Land(A);
        _holding.Begin(B, overOld: true, bpmMultiplier: 2);
        _holding.Begin(C, overOld: true, bpmMultiplier: 1);
        Expect(DeckContents.LoadingOverOld, C, DeckLoadState.Loading);

        Assert.Equal(2, _holding.GiveBack());

        Expect(DeckContents.Loaded, A, DeckLoadState.Loaded);
    }
}
