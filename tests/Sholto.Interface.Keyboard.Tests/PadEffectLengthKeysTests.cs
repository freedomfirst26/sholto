using Avalonia.Input;
using Sholto.Data.PadEffects;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.Keyboard.Tests;

public class PadEffectLengthKeysTests
{
    private readonly FakeKeyboard _keyboard = new();
    private readonly RecordingCommandSender _sender = new();

    public PadEffectLengthKeysTests() =>
        new KeyboardInputFactory().Create(_keyboard, _sender).Start();

    public static TheoryData<Key, ICommand> KeyCommands()
    {
        Origin O(string control, string id) => new(InterfaceIds.Keyboard, control, id, -1);
        return new()
        {
            { Key.OemComma, new ChangePadEffectLength(-1, -1, O("key.,", "padeffect.shorter")) },
            { Key.OemPeriod, new ChangePadEffectLength(-1, +1, O("key..", "padeffect.longer")) },
        };
    }

    [Theory]
    [MemberData(nameof(KeyCommands))]
    public void Each_length_key_sends_its_command(Key key, ICommand expected)
    {
        var args = _keyboard.Press(key, KeyModifiers.None);

        Assert.Equal(expected, Assert.Single(_sender.Sent));
        Assert.True(args.Handled);
    }

    [Theory]
    [MemberData(nameof(KeyCommands))]
    public void Shift_is_ignored(Key key, ICommand expected)
    {
        _keyboard.Press(key, KeyModifiers.Shift);

        Assert.Equal(expected, Assert.Single(_sender.Sent));
    }

    [Theory]
    [InlineData(Key.OemComma, KeyModifiers.Alt)]
    [InlineData(Key.OemPeriod, KeyModifiers.Control)]
    public void Ctrl_or_Alt_chords_do_not_change_the_length(Key key, KeyModifiers modifiers)
    {
        _keyboard.Press(key, modifiers);

        Assert.Empty(_sender.Sent);
    }

    [Theory]
    [InlineData(Key.F)]
    [InlineData(Key.E)]
    [InlineData(Key.R)]
    [InlineData(Key.V)]
    [InlineData(Key.OemMinus)]
    [InlineData(Key.OemPlus)]
    public void The_keys_of_the_removed_Beat_FX_do_nothing(Key key)
    {
        var args = _keyboard.Press(key, KeyModifiers.None);

        Assert.Empty(_sender.Sent);
        Assert.False(args.Handled);
    }
}
