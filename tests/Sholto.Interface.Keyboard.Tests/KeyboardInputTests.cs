using Avalonia.Input;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;

namespace Sholto.Interface.Keyboard.Tests;

public class KeyboardInputTests
{
    private readonly FakeKeyboard _keyboard = new();
    private readonly RecordingCommandSender _sender = new();

    public KeyboardInputTests() =>
        new KeyboardInputFactory(phraseTransitions: true).Create(_keyboard, _sender).Start();

    [Fact]
    public void P_sends_play_on_deck_one_synchronously_and_marks_the_key_handled()
    {
        var args = _keyboard.Press(Key.P);

        var play = Assert.IsType<TogglePlay>(Assert.Single(_sender.Sent));
        Assert.Equal(0, play.Deck);
        Assert.Equal(new Origin(InterfaceIds.Keyboard, "key.p", "play.press", 0), play.Origin);
        Assert.True(args.Handled);
    }

    [Fact]
    public void Shift_P_plays_deck_two()
    {
        _keyboard.Press(Key.P, KeyModifiers.Shift);
        var play = Assert.IsType<TogglePlay>(Assert.Single(_sender.Sent));
        Assert.Equal(1, play.Deck);
        Assert.Equal(1, play.Origin.Deck);
    }

    [Theory]
    [InlineData(KeyModifiers.None, 0)]
    [InlineData(KeyModifiers.Shift, 1)]
    public void Play_queue_sends_QueueTransition(KeyModifiers modifiers, int deck)
    {
        var args = _keyboard.Press(Key.T, modifiers);

        var queue = Assert.IsType<QueueTransition>(Assert.Single(_sender.Sent));
        Assert.Equal(deck, queue.ToDeck);
        Assert.Equal(new Origin(InterfaceIds.Keyboard, "key.t", "play.queue", deck), queue.Origin);
        Assert.True(args.Handled);
    }

    [Fact]
    public void The_number_keys_load_the_highlighted_track_into_a_deck()
    {
        _keyboard.Press(Key.D1);
        _keyboard.Press(Key.D2);
        Assert.Equal([0, 1], _sender.Sent.Cast<LoadSelectedIntoDeck>().Select(c => c.Deck));
    }

    [Fact]
    public void Shift_and_the_number_keys_load_directly_into_deck_one_or_two()
    {
        _keyboard.Press(Key.D1, KeyModifiers.Shift);
        _keyboard.Press(Key.NumPad2, KeyModifiers.Shift);
        Assert.Equal([0, 1], _sender.Sent.Cast<LoadSelectedIntoDeck>().Select(c => c.Deck));
    }

    [Fact]
    public void Ctrl_Z_undoes_the_last_load_and_nothing_else_with_Z_does()
    {
        var args = _keyboard.Press(Key.Z, KeyModifiers.Control);

        var undo = Assert.IsType<UndoLastLoad>(Assert.Single(_sender.Sent));
        Assert.Equal(new Origin(InterfaceIds.Keyboard, "key.ctrl+z", "load.undo"), undo.Origin);
        Assert.True(args.Handled);

        _keyboard.Press(Key.Z);
        _keyboard.Press(Key.Z, KeyModifiers.Control | KeyModifiers.Shift);
        Assert.Single(_sender.Sent);
    }

    [Fact]
    public void M_saves_a_memory_point_and_G_opens_the_grid_editor()
    {
        _keyboard.Press(Key.M, KeyModifiers.Shift);
        _keyboard.Press(Key.G);

        Assert.Equal(1, Assert.IsType<AddMarker>(_sender.Sent[0]).Deck);
        Assert.IsType<OpenGridEditor>(_sender.Sent[1]);
    }

    [Theory]
    [InlineData(KeyModifiers.None, 0)]
    [InlineData(KeyModifiers.Shift, 1)]
    public void C_toggles_headphone_cue_on_deck_one_and_shift_C_on_deck_two(KeyModifiers modifiers, int deck)
    {
        var args = _keyboard.Press(Key.C, modifiers);

        var cue = Assert.IsType<ToggleHeadphoneCue>(Assert.Single(_sender.Sent));
        Assert.Equal(deck, cue.Deck);
        Assert.Equal(new Origin(InterfaceIds.Keyboard, "key.c", "headphonecue.toggle", deck), cue.Origin);
        Assert.True(args.Handled);
    }

    [Fact]
    public void The_loop_keys_send_loop_in_out_and_reloop_on_the_shift_chosen_deck()
    {
        var args = _keyboard.Press(Key.I);
        _keyboard.Press(Key.O, KeyModifiers.Shift);
        _keyboard.Press(Key.L);

        Assert.Equal(new PressLoopIn(0, new Origin(InterfaceIds.Keyboard, "key.i", "loop.in", 0)), _sender.Sent[0]);
        Assert.Equal(new PressLoopOut(1, new Origin(InterfaceIds.Keyboard, "key.o", "loop.out", 1)), _sender.Sent[1]);
        Assert.Equal(new Reloop(0, new Origin(InterfaceIds.Keyboard, "key.l", "beatloop.shift", 0)), _sender.Sent[2]);
        Assert.True(args.Handled);
    }

    [Fact]
    public void The_bracket_keys_call_memory_points_and_backspace_deletes_the_called_one()
    {
        _keyboard.Press(Key.OemOpenBrackets);
        _keyboard.Press(Key.OemCloseBrackets, KeyModifiers.Shift);
        var args = _keyboard.Press(Key.Back, KeyModifiers.Shift);

        Assert.Equal(new PressCueLoopCall(0, CallDirection.Previous, new Origin(InterfaceIds.Keyboard, "key.[", "cueloopcall.prev", 0)), _sender.Sent[0]);
        Assert.Equal(new PressCueLoopCall(1, CallDirection.Next, new Origin(InterfaceIds.Keyboard, "key.]", "cueloopcall.next", 1)), _sender.Sent[1]);
        Assert.Equal(new DeleteCalledMemory(1, new Origin(InterfaceIds.Keyboard, "key.backspace", "cueloopcall.prev.shift", 1)), _sender.Sent[2]);
        Assert.True(args.Handled);
    }

    [Fact]
    public void Ctrl_L_sends_nothing_and_stays_unhandled_for_the_search_overlay()
    {
        var args = _keyboard.Press(Key.L, KeyModifiers.Control);
        Assert.Empty(_sender.Sent);
        Assert.False(args.Handled);
    }

    [Fact]
    public void A_key_that_is_not_a_gesture_sends_nothing_and_stays_unhandled_so_typing_in_search_works()
    {
        var args = _keyboard.Press(Key.A);

        Assert.Empty(_sender.Sent);
        Assert.False(args.Handled);
    }

    [Fact]
    public void Every_recognised_key_is_sent_and_handled_whatever_the_apps_mode()
    {
        // The keyboard has no notion of Inspect: the App's gate decides whether the command runs.
        foreach (var key in new[] { Key.P, Key.D1, Key.D2, Key.M, Key.G, Key.I, Key.O, Key.L, Key.OemOpenBrackets, Key.OemCloseBrackets, Key.Back })
            Assert.True(_keyboard.Press(key).Handled, key.ToString());

        Assert.Equal(11, _sender.Sent.Count);
    }
}
