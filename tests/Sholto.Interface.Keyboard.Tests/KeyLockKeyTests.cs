using Avalonia.Input;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.Keyboard.Tests;

public class KeyLockKeyTests
{
    private readonly FakeKeyboard _keyboard = new();
    private readonly RecordingCommandSender _sender = new();

    public KeyLockKeyTests() =>
        new KeyboardInputFactory().Create(_keyboard, _sender).Start();

    [Theory]
    [InlineData(KeyModifiers.None, 0)]
    [InlineData(KeyModifiers.Shift, 1)]
    public void K_toggles_key_lock_on_deck_one_and_shift_K_on_deck_two(KeyModifiers modifiers, int deck)
    {
        var args = _keyboard.Press(Key.K, modifiers);

        var toggle = Assert.IsType<ToggleKeyLock>(Assert.Single(_sender.Sent));
        Assert.Equal(deck, toggle.Deck);
        Assert.Equal(new Origin(InterfaceIds.Keyboard, "key.k", "keylock.toggle", deck), toggle.Origin);
        Assert.True(args.Handled);
    }

    [Theory]
    [InlineData(KeyModifiers.Control)]
    [InlineData(KeyModifiers.Alt)]
    [InlineData(KeyModifiers.Control | KeyModifiers.Shift)]
    public void Ctrl_or_Alt_K_is_not_key_lock(KeyModifiers modifiers)
    {
        _keyboard.Press(Key.K, modifiers);

        Assert.Empty(_sender.Sent);
    }
}
