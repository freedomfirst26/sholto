using Sholto.App.Decks;

namespace Sholto.App.Performance;

public interface IBeatPairReader
{
    (BeatPosition First, BeatPosition Second) Read(IDeckSession first, IDeckSession second);
}
