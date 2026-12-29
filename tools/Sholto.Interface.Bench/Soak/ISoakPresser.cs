namespace Sholto.Interface.Bench.Soak;

/// <summary>The control script: sets the decks up, then presses controls and loads tracks while they play. All on the calling
/// thread but the stem preparation, as in the app.</summary>
public interface ISoakPresser
{
    /// <summary>Loads and starts every deck of <paramref name="engine"/>, before its render loop starts.</summary>
    void Start(ISoakEngine engine, int decks);

    /// <summary>Does what is due at <paramref name="elapsed"/>.</summary>
    void Tick(TimeSpan elapsed);

    /// <summary>Drops any load still being prepared.</summary>
    void Finish();

    /// <summary>Orders that threw since <see cref="Start"/>.</summary>
    long Refused { get; }

    /// <summary>The message of the first of them, or null.</summary>
    string? FirstRefusal { get; }
}
