using Sholto.App.Decks;

namespace Sholto.App.Performance;

public static class HalfDoubleCorrectionExtensions
{
    private const double Same = 1e-3;

    /// <summary>True when both decks have the same half/double correction. Only then do equal BPMs mean equal grid beats: a
    /// 128 corrected to 64 has two grid beats for each beat of a real 64, so their bar phases cannot be compared.</summary>
    public static bool HasSameCorrection(this IDeckSession deck, IDeckSession other) =>
        Math.Abs(deck.BpmMultiplier - other.BpmMultiplier) < Same;
}
