using Sholto.App.Decks;

namespace Sholto.App.Performance;

public sealed class BeatPairReader(IBeatPositionReader positions) : IBeatPairReader
{
    private const int PairReadAttempts = 3;

    private readonly IBeatPositionReader _positions = positions;

    /// <summary>Both decks' beat positions from the same audio period. The audio callback moves each deck's play
    /// position on its own thread, a whole period (20 ms on the desk) at a time; one landing between the two reads tears
    /// the pair by that period, a phantom error a snap would turn into a real seek forward and, next time, back. Re-read
    /// until the first deck held still across both reads.</summary>
    public (BeatPosition First, BeatPosition Second) Read(IDeckSession first, IDeckSession second)
    {
        BeatPosition a = default, b = default;
        for (int i = 0; i < PairReadAttempts; i++)
        {
            double before = first.PlaybackSeconds;
            a = _positions.Read(first);
            b = _positions.Read(second);
            if (first.PlaybackSeconds == before) break;
        }
        return (a, b);
    }
}
