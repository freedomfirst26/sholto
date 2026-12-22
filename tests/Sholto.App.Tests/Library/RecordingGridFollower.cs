using Sholto.App.Decks.MarkerGrid;
using Sholto.App.Library.Markers;

namespace Sholto.App.Tests.Library;

/// <summary>A grid follower that records the store it was attached to and moves nothing.</summary>
internal sealed class RecordingGridFollower : IDeckGridFollower
{
    public IMarkerGridStore? Attached { get; private set; }

    public void Attach(IMarkerGridStore store) => Attached = store;
}
