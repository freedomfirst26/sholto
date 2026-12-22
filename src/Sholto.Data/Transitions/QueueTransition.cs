using Sholto.Data.Messaging;

namespace Sholto.Data.Transitions;

/// <summary>Queue the paused deck <paramref name="ToDeck"/> to come in on the playing deck's next phrase line;
/// sent again while it is queued, it cancels. Command (SHIFT + PLAY on the controller, T on the keyboard).</summary>
public readonly record struct QueueTransition(int ToDeck, Origin Origin) : ICommand;
