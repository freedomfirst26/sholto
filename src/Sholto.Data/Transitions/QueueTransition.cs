using Sholto.Data.Messaging;

namespace Sholto.Data.Transitions;

/// <summary>Queue the paused deck <paramref name="ToDeck"/> to start on the playing deck's next phrase line;
/// sent again while it is queued, it cancels. Command (SHIFT + PLAY on the controller, T on the keyboard).</summary>
public readonly record struct QueueTransition(int ToDeck, Origin Origin) : IDeckCommand
{
    /// <summary>The deck being queued: the one that has to be ready.</summary>
    public int Deck => ToDeck;
}
