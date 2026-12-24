using Sholto.App.Library.SetLists;
using Sholto.App.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

/// <summary>Lets every draft through except one leaving at <paramref name="badBar"/>, or one between songs that are not ready.</summary>
internal sealed class FixedJoinCheck(int badBar = -1) : IJoinCheck
{
    private readonly int _badBar = badBar;

    public JoinReading Read(StoredSetJoin join, SongProfile from, SongProfile to) => new(join.FromBar, join.ToBar, (int)join.Settings.Length, JoinState.Ready);

    public string? Problem(SetJoinDraft draft, SongProfile from, SongProfile to)
    {
        if (from.State != SongProfileState.Ready || to.State != SongProfileState.Ready) return "not analysed";
        return draft.FromBar == _badBar ? "runs past its end" : null;
    }
}
