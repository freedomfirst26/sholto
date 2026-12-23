using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>How far the <see cref="AnalyzeSongs"/> run is. State, a singleton (slot 0).</summary>
public readonly record struct SongAnalysisProgressChanged(int Done, int Failed, int Total, bool Running) : IStateEvent
{
    public int Slot => 0;
}
