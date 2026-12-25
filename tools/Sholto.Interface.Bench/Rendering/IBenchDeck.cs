using Sholto.App.Audio.Decks;
using Sholto.Interface.Bench.Engines;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>Builds the offline engine and the engine-attached decks Bench renders and measures through.</summary>
public interface IBenchDeck
{
    /// <summary>A fresh offline engine; opens no playback device.</summary>
    IBenchEngine CreateEngine();

    /// <summary>A deck attached to <paramref name="engine"/>.</summary>
    Deck Create(IBenchEngine engine);

    /// <summary>Attaches, loads and starts playback of <paramref name="filePath"/> at <paramref name="gain"/>.</summary>
    Deck LoadAndPlay(IBenchEngine engine, string filePath, float gain);
}
