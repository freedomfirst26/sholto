using Sholto.App.Decks;

namespace Sholto.App.Performance;

public static class PlaybackRateExtensions
{
    public static double PlaybackRate(this IDeckSession deck)
    {
        double source = deck.Analysis.Basic?.Bpm ?? 0;
        return source > 0 ? deck.EffectiveBpm / source : 1;
    }
}
