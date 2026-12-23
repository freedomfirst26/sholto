using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <summary>Follows a set while it plays: loads the next song into the free deck and arms the planned join. It never presses
/// PLAY on an outgoing deck, stops a deck, moves a fader or replaces a playing deck. App thread only.</summary>
public interface ISetPlayer : IFrameTickHandler, ICommandHandler<StartSetList>, ICommandHandler<StopSetList>,
    IEventHandler<SetListsChanged>, IEventHandler<TrackLoadFailed>
{
    /// <summary>Subscribe to the frame clock. Call after the transition conductor's Start.</summary>
    void Start();
}
