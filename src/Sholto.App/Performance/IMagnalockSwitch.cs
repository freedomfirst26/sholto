using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.App.Performance;

/// <summary>Whether Magnalock may act by itself: the one place that holds it. The magnet obeys it
/// (<see cref="IMagnetSnap"/>), the lifecycle remembers it. Publishes <see cref="MagnalockChanged"/>. App thread only.</summary>
public interface IMagnalockSwitch : ICommandHandler<ToggleMagnalock>
{
    bool On { get; }

    /// <summary>The value changed, by the DJ or by <see cref="Restore"/>.</summary>
    event Action<bool>? Changed;

    /// <summary>The DJ switched it, with the new value; not raised by <see cref="Restore"/>. The lifecycle remembers it.</summary>
    event Action<bool>? Chosen;

    /// <summary>Announce the current state.</summary>
    void Start();

    /// <summary>The setting from disk: never raises <see cref="Chosen"/>.</summary>
    void Restore(bool on);
}
