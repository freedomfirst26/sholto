using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;

namespace Sholto.App.SetLists;

/// <summary>Follows a set while the DJ plays it: knows which song plays and which is next, loads the next one when asked, and
/// leaves its planned join for the phrase transition (<see cref="Transitions.IPlannedJoins"/>), which runs it once the DJ queues
/// it. It never presses PLAY, queues or cancels a transition, stops a deck, moves a fader or replaces a playing deck. App thread
/// only.</summary>
public interface ISetPlayer : IFrameTickHandler, ICommandHandler<StartSetList>, ICommandHandler<StopSetList>, ICommandHandler<LoadNextSetSong>,
    IEventHandler<SetListsChanged>, IEventHandler<TrackLoadFailed>, IEventHandler<TransitionChanged>
{
    /// <summary>Subscribe to the frame clock. Call after the transition conductor's Start.</summary>
    void Start();
}
