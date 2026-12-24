using Sholto.Data.Messaging;

namespace Sholto.Data.ProblemReports;

/// <summary>Sholto crashed the last time it ran. Published once at start, and only then: an interface may offer to save a
/// problem report. State, so a window built later is told too.</summary>
public readonly record struct LastRunCrashed() : IStateEvent
{
    public int Slot => 0;
}
