using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.MainUI.Tests.ViewModels;

/// <summary>The lock beside the key chip: it shows what the App last said for its own deck, and a click is one
/// <see cref="ToggleKeyLock"/> for that deck.</summary>
[Collection(DeckViewModelCollection.Name)]
public class DeckViewModelKeyLockTests
{
    private readonly DeckViewModelRig rig = new();

    [Fact]
    public void KeyLockOn_follows_DeckKeyLockChanged_for_its_own_deck()
    {
        rig.Bus.Publish(new DeckKeyLockChanged(0, true));
        Assert.True(rig.Deck.KeyLockOn);
        Assert.Equal("Key lock: on", rig.Deck.KeyLockTip);
        Assert.Contains(nameof(rig.Deck.KeyLockOn), rig.Changed);

        rig.Bus.Publish(new DeckKeyLockChanged(0, false));
        Assert.False(rig.Deck.KeyLockOn);
        Assert.Equal("Key lock: off", rig.Deck.KeyLockTip);
    }

    [Fact]
    public void The_other_decks_key_lock_is_ignored()
    {
        rig.Bus.Publish(new DeckKeyLockChanged(1, true));

        Assert.False(rig.Deck.KeyLockOn);
        Assert.DoesNotContain(nameof(rig.Deck.KeyLockOn), rig.Changed);
    }

    [Fact]
    public void A_late_view_model_shows_the_last_state()
    {
        rig.Bus.Publish(new DeckKeyLockChanged(1, true));

        Assert.True(rig.NewDeck(1).KeyLockOn);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void The_click_sends_ToggleKeyLock_for_its_deck_from_the_lock(int deck)
    {
        var sent = rig.Record<ToggleKeyLock>();

        rig.NewDeck(deck).ToggleKeyLock();

        var command = Assert.Single(sent.Received);
        Assert.Equal(deck, command.Deck);
        Assert.Equal(new Origin(InterfaceIds.MainUI, "deck.keylock", "click", deck), command.Origin);
    }
}
