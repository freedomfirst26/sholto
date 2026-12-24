using Sholto.App.SetLists;
using Sholto.Data.Loading;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.SetLists;

internal sealed class IdleSetPlayer : ISetPlayer
{
    public void Start() { }

    public void OnFrame(DateTime now) { }

    public void Handle(in StartSetList command) { }

    public void Handle(in StopSetList command) { }

    public void Handle(in LoadNextSetSong command) { }

    public void Handle(in SetListsChanged e) { }

    public void Handle(in TrackLoadFailed e) { }

    public void Handle(in TransitionChanged e) { }
}
