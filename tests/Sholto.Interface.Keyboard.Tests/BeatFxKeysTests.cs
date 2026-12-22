using Avalonia.Input;
using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.Keyboard.Tests;

public class BeatFxKeysTests
{
    private readonly FakeKeyboard _keyboard = new();
    private readonly RecordingCommandSender _sender = new();

    public BeatFxKeysTests() =>
        new KeyboardInputFactory().Create(_keyboard, _sender).Start();

    public static TheoryData<Key, ICommand> KeyCommands()
    {
        Origin O(string control, string id) => new(InterfaceIds.Keyboard, control, id, -1);
        return new()
        {
            { Key.F, new ToggleBeatFx(O("key.f", "beatfx.toggle")) },
            { Key.E, new StepBeatFxSelect(-1, O("key.e", "beatfx.select.prev")) },
            { Key.R, new StepBeatFxSelect(+1, O("key.r", "beatfx.select.next")) },
            { Key.OemComma, new ChangeBeatFxLength(-1, -1, O("key.,", "beatfx.shorter")) },
            { Key.OemPeriod, new ChangeBeatFxLength(-1, +1, O("key..", "beatfx.longer")) },
            { Key.OemMinus, new NudgeBeatFxLevel(-1, O("key.-", "beatfx.level.down")) },
            { Key.OemPlus, new NudgeBeatFxLevel(+1, O("key.=", "beatfx.level.up")) },
            { Key.V, new CycleBeatFxChannel(O("key.v", "beatfx.channel")) },
        };
    }

    [Theory]
    [MemberData(nameof(KeyCommands))]
    public void Each_beat_fx_key_sends_its_command(Key key, ICommand expected)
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
    [InlineData(Key.F, KeyModifiers.Control)]
    [InlineData(Key.E, KeyModifiers.Alt)]
    [InlineData(Key.R, KeyModifiers.Control)]
    [InlineData(Key.OemComma, KeyModifiers.Alt)]
    [InlineData(Key.OemPeriod, KeyModifiers.Control)]
    [InlineData(Key.OemMinus, KeyModifiers.Control)]
    [InlineData(Key.OemPlus, KeyModifiers.Alt)]
    [InlineData(Key.V, KeyModifiers.Control | KeyModifiers.Shift)]
    public void Ctrl_or_Alt_chords_are_not_beat_fx(Key key, KeyModifiers modifiers)
    {
        _keyboard.Press(key, modifiers);

        Assert.Empty(_sender.Sent);
    }
}
