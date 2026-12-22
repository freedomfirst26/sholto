using Avalonia.Input;
using Sholto.Data.Messaging;

namespace Sholto.Interface.Keyboard;

/// <summary>Only keys with a DDJ-FLX4 equivalent (or that act on a deck like one) are gestures;
/// everything else a key does is UI chrome and stays in <c>MainWindow</c>. Shift picks deck 2 for the
/// per-deck keys. T (queue a phrase transition) is a gesture only without Ctrl or Alt, so the search
/// overlay's Ctrl+T stays with the UI; K (Key lock) likewise only without Ctrl or Alt. The loop and memory keys (I, O, L, [, ], Backspace) are gestures only without Ctrl or
/// Alt, so chords such as the search overlay's Ctrl+L stay with the UI. The Beat FX keys (F on/off, E / R effect,
/// , / . beats, - / = level, V channel) act on the one Beat FX unit (deck -1): gestures only without Ctrl or Alt, and
/// Shift is ignored.</summary>
internal sealed class KeyboardGestureRecognizer(bool phraseTransitions) : IKeyboardGestureRecognizer
{
    /// <summary>False: T is not a gesture (it was unmapped before phrase transitions existed).</summary>
    private readonly bool _phraseTransitions = phraseTransitions;

    public KeyboardGesture? Recognize(KeyboardEvent key)
    {
        var ctrl = (key.Modifiers & KeyModifiers.Control) != 0;
        var shift = (key.Modifiers & KeyModifiers.Shift) != 0;
        if (key.Key == Key.Z) return ctrl && !shift ? new KeyboardGesture(KeyboardGestureIds.LoadUndo, Origin.NoDeck, "key.ctrl+z") : null;
        var shiftDeck = shift ? 1 : 0;
        if (key.Key == Key.T)
            return _phraseTransitions && (key.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt)) == 0
                ? new KeyboardGesture(KeyboardGestureIds.PlayQueue, shiftDeck, "key.t") : null;
        if (key.Key == Key.K)
            return (key.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt)) == 0
                ? new KeyboardGesture(KeyboardGestureIds.KeyLockToggle, shiftDeck, "key.k") : null;
        if (LoopOrMemory(key.Key, shiftDeck) is { } loop)
            return (key.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt)) == 0 ? loop : null;
        if (BeatFx(key.Key) is { } beatFx)
            return (key.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt)) == 0 ? beatFx : null;
        return key.Key switch
        {
            Key.D1 or Key.NumPad1 => new KeyboardGesture(KeyboardGestureIds.LoadPress, 0, "key.1"),
            Key.D2 or Key.NumPad2 => new KeyboardGesture(KeyboardGestureIds.LoadPress, 1, "key.2"),
            Key.P => new KeyboardGesture(KeyboardGestureIds.PlayPress, shiftDeck, "key.p"),
            Key.M => new KeyboardGesture(KeyboardGestureIds.MarkerAdd, shiftDeck, "key.m"),
            Key.C => new KeyboardGesture(KeyboardGestureIds.HeadphoneCueToggle, shiftDeck, "key.c"),
            Key.G => new KeyboardGesture(KeyboardGestureIds.GridEditOpen, Origin.NoDeck, "key.g"),
            _ => null,
        };
    }

    private KeyboardGesture? BeatFx(Key key) => key switch
    {
        Key.F => new KeyboardGesture(KeyboardGestureIds.BeatFxToggle, Origin.NoDeck, "key.f"),
        Key.E => new KeyboardGesture(KeyboardGestureIds.BeatFxSelectPrevious, Origin.NoDeck, "key.e"),
        Key.R => new KeyboardGesture(KeyboardGestureIds.BeatFxSelectNext, Origin.NoDeck, "key.r"),
        Key.OemComma => new KeyboardGesture(KeyboardGestureIds.BeatFxShorter, Origin.NoDeck, "key.,"),
        Key.OemPeriod => new KeyboardGesture(KeyboardGestureIds.BeatFxLonger, Origin.NoDeck, "key.."),
        Key.OemMinus => new KeyboardGesture(KeyboardGestureIds.BeatFxLevelDown, Origin.NoDeck, "key.-"),
        Key.OemPlus => new KeyboardGesture(KeyboardGestureIds.BeatFxLevelUp, Origin.NoDeck, "key.="),
        Key.V => new KeyboardGesture(KeyboardGestureIds.BeatFxChannel, Origin.NoDeck, "key.v"),
        _ => null,
    };

    private KeyboardGesture? LoopOrMemory(Key key, int deck) => key switch
    {
        Key.I => new KeyboardGesture(KeyboardGestureIds.LoopIn, deck, "key.i"),
        Key.O => new KeyboardGesture(KeyboardGestureIds.LoopOut, deck, "key.o"),
        Key.L => new KeyboardGesture(KeyboardGestureIds.Reloop, deck, "key.l"),
        Key.OemOpenBrackets => new KeyboardGesture(KeyboardGestureIds.CueLoopCallPrevious, deck, "key.["),
        Key.OemCloseBrackets => new KeyboardGesture(KeyboardGestureIds.CueLoopCallNext, deck, "key.]"),
        Key.Back => new KeyboardGesture(KeyboardGestureIds.DeleteCalledMemory, deck, "key.backspace"),
        _ => null,
    };
}
