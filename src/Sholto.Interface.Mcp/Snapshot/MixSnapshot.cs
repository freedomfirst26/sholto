using Sholto.Data.BeatFx;
using Sholto.Data.Library;
using Sholto.Data.Loading;
using Sholto.Data.Mixer;
using Sholto.Data.Recording;
using Sholto.Data.Transitions;

namespace Sholto.Interface.Mcp.Snapshot;

/// <summary>Latest value of each state event that belongs to no one deck. Plain mutable data, app thread only.</summary>
public sealed class MixSnapshot
{
    public CrossfaderChanged Crossfader { get; set; }
    public BeatFxChanged BeatFx { get; set; }
    public TransitionChanged Transition { get; set; }
    public LoadConfirmPending LoadConfirm { get; set; }
    public MagnetLinkChanged Magnet { get; set; }
    public MixRecordingChanged Recording { get; set; }
    public SelectionChanged Selection { get; set; }
    public bool StartupSettled { get; set; }

    /// <summary>Whether phrase transitions are switched on (Features.PhraseTransitions); set once, at construction.</summary>
    public bool PhraseTransitionsOn { get; set; }
}
