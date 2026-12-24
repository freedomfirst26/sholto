namespace Sholto.App.Transitions;

/// <summary>What the DJ moved on <paramref name="Deck"/> since the baseline. <paramref name="Eq"/> by band (0 low, 1 mid,
/// 2 high), <paramref name="Stems"/> by group (0 drums, 1 vocals, 2 instrumental); <paramref name="Gain"/> is the channel fader
/// or the crossfader. The arrays belong to the watcher and are rewritten by its next poll of the same deck.</summary>
public readonly record struct TransitionTouches(int Deck, bool[] Eq, bool[] Stems, bool Gain);
