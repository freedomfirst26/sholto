using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.PhraseTransitions;

/// <summary>What the transition painter draws on one deck's waveform: the window (null draws nothing), the theme's
/// transition colour, the waveform background, used as the ink of the countdown badge, and the two decks' own colours for
/// the level lines.</summary>
internal readonly record struct WaveformTransitionLayer(WaveformTransitionWindow? Window, SKColor Colour, SKColor Ink,
    SKColor Deck1, SKColor Deck2);
