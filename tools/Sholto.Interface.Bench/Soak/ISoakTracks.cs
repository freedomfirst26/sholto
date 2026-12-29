namespace Sholto.Interface.Bench.Soak;

/// <summary>The generated audio the decks play.</summary>
public interface ISoakTracks
{
    /// <summary>The same arrays each time for a deck: made once, and only read.</summary>
    SoakDeckTracks For(int deck);
}
