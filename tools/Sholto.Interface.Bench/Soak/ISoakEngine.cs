using Sholto.App.Audio.Playback;

namespace Sholto.Interface.Bench.Soak;

/// <summary>One sound engine under soak: its decks, and a render loop paced in real time with no sound card. The loop runs on
/// one dedicated thread at normal priority and calls the engine's render once per block. For the C# engine that thread is a
/// managed one, as the app's callback runs managed code. For the native engine it must be a thread the .NET runtime does not
/// know, or the soak measures the pause it is meant to rule out.</summary>
public interface ISoakEngine : IDisposable
{
    /// <summary>Attached and ready to load. Called, as the rest of this interface is, from the one control thread.</summary>
    IDeckPlayback Deck(int index);

    /// <summary>Starts the render loop.</summary>
    void Start();

    /// <summary>Stops the render loop and waits for it to end.</summary>
    void Stop();

    /// <summary>The control thread's housekeeping between orders (an engine with an event queue polls it here).</summary>
    void Tick();

    /// <summary>The counts so far. Safe while the loop runs.</summary>
    SoakCounters Read();
}
