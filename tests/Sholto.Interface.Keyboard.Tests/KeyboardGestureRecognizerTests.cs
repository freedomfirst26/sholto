using Avalonia.Input;

namespace Sholto.Interface.Keyboard.Tests;

public class KeyboardGestureRecognizerTests
{
    private readonly KeyboardGestureRecognizer _recognizer = new(phraseTransitions: true);

    private KeyboardGesture? Recognize(Key key, KeyModifiers modifiers = KeyModifiers.None) =>
        _recognizer.Recognize(new KeyboardEvent(key, modifiers));

    [Theory]
    [InlineData(Key.D1, 0)]
    [InlineData(Key.NumPad1, 0)]
    [InlineData(Key.D2, 1)]
    [InlineData(Key.NumPad2, 1)]
    public void The_number_keys_load_into_their_deck(Key key, int deck)
    {
        var g = Recognize(key);
        Assert.Equal(("load.press", deck), (g!.Value.Id, g.Value.Deck));
    }

    [Fact]
    public void P_plays_deck_one_and_shift_P_plays_deck_two()
    {
        Assert.Equal(("play.press", 0), (Recognize(Key.P)!.Value.Id, Recognize(Key.P)!.Value.Deck));
        Assert.Equal(1, Recognize(Key.P, KeyModifiers.Shift)!.Value.Deck);
    }

    [Fact]
    public void With_phrase_transitions_off_T_is_not_a_gesture()
    {
        var off = new KeyboardGestureRecognizer(phraseTransitions: false);
        Assert.Null(off.Recognize(new KeyboardEvent(Key.T, KeyModifiers.None)));
        Assert.Null(off.Recognize(new KeyboardEvent(Key.T, KeyModifiers.Shift)));
    }

    [Fact]
    public void T_queues_deck_one()
    {
        var g = Recognize(Key.T)!.Value;
        Assert.Equal(("play.queue", 0, "key.t"), (g.Id, g.Deck, g.ControlId));
    }

    [Fact]
    public void Shift_T_queues_deck_two()
    {
        var g = Recognize(Key.T, KeyModifiers.Shift)!.Value;
        Assert.Equal(("play.queue", 1, "key.t"), (g.Id, g.Deck, g.ControlId));
    }

    [Theory]
    [InlineData(KeyModifiers.Control)]
    [InlineData(KeyModifiers.Alt)]
    [InlineData(KeyModifiers.Control | KeyModifiers.Shift)]
    public void Ctrl_T_is_not_a_queue(KeyModifiers modifiers) =>
        // Ctrl+T is the search overlay's; Ctrl or Alt with T is never a deck gesture.
        Assert.Null(Recognize(Key.T, modifiers));

    [Fact]
    public void M_saves_a_memory_point_on_the_shift_chosen_deck_and_G_opens_the_grid_editor_with_no_deck()
    {
        Assert.Equal(("marker.add", 0), (Recognize(Key.M)!.Value.Id, Recognize(Key.M)!.Value.Deck));
        Assert.Equal(1, Recognize(Key.M, KeyModifiers.Shift)!.Value.Deck);
        Assert.Equal(("gridedit.open", -1), (Recognize(Key.G)!.Value.Id, Recognize(Key.G)!.Value.Deck));
    }

    [Fact]
    public void C_toggles_headphone_cue_on_deck_one_and_shift_C_on_deck_two()
    {
        var one = Recognize(Key.C)!.Value;
        var two = Recognize(Key.C, KeyModifiers.Shift)!.Value;
        Assert.Equal(("headphonecue.toggle", 0, "key.c"), (one.Id, one.Deck, one.ControlId));
        Assert.Equal(("headphonecue.toggle", 1, "key.c"), (two.Id, two.Deck, two.ControlId));
    }

    [Theory]
    [InlineData(Key.I, "loop.in", "key.i")]
    [InlineData(Key.O, "loop.out", "key.o")]
    [InlineData(Key.L, "beatloop.shift", "key.l")]
    [InlineData(Key.OemOpenBrackets, "cueloopcall.prev", "key.[")]
    [InlineData(Key.OemCloseBrackets, "cueloopcall.next", "key.]")]
    [InlineData(Key.Back, "cueloopcall.prev.shift", "key.backspace")]
    public void The_loop_and_memory_keys_act_on_deck_one_and_with_shift_on_deck_two(Key key, string id, string control)
    {
        var one = Recognize(key)!.Value;
        var two = Recognize(key, KeyModifiers.Shift)!.Value;
        Assert.Equal((id, 0, control), (one.Id, one.Deck, one.ControlId));
        Assert.Equal((id, 1, control), (two.Id, two.Deck, two.ControlId));
    }

    [Fact]
    public void ShiftOIsLoopOutDeck2() =>
        Assert.Equal(("loop.out", 1), (Recognize(Key.O, KeyModifiers.Shift)!.Value.Id, Recognize(Key.O, KeyModifiers.Shift)!.Value.Deck));

    [Fact]
    public void OpenBracketIsCallPrevious() => Assert.Equal("cueloopcall.prev", Recognize(Key.OemOpenBrackets)!.Value.Id);

    [Fact]
    public void BackspaceIsDeleteCalledMemory() => Assert.Equal("cueloopcall.prev.shift", Recognize(Key.Back)!.Value.Id);

    [Theory]
    [InlineData(Key.I)]
    [InlineData(Key.O)]
    [InlineData(Key.L)]
    [InlineData(Key.OemOpenBrackets)]
    [InlineData(Key.OemCloseBrackets)]
    [InlineData(Key.Back)]
    public void CtrlLIsNotAGesture(Key key)
    {
        // Ctrl+L is the search overlay's "load to Track List"; Ctrl or Alt with any loop/memory key is never a deck gesture.
        Assert.Null(Recognize(key, KeyModifiers.Control));
        Assert.Null(Recognize(key, KeyModifiers.Alt));
        Assert.Null(Recognize(key, KeyModifiers.Control | KeyModifiers.Shift));
    }

    [Theory]
    [InlineData(Key.A)]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    [InlineData(Key.D3)]
    public void Every_other_key_is_not_a_gesture(Key key) => Assert.Null(Recognize(key));
}
