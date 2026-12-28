using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Output;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Engines;

/// <summary>One offline sound engine and its decks: the C# one or the Rust one. No playback device is opened.</summary>
public interface IBenchEngine : IDisposable
{
    /// <summary>A deck of this engine, not yet attached.</summary>
    Deck CreateDeck();

    /// <summary>Attaches a deck of this engine: its effect chain exists from here on.</summary>
    void Attach(Deck deck);

    /// <summary>The bus the device callback would pull, over <paramref name="decks"/> (all of them this engine's).</summary>
    IBenchOutput CreateOutput(AudioFormat deviceFormat, IReadOnlyList<Deck> decks, ICueOutputRouterFactory routers);
}
