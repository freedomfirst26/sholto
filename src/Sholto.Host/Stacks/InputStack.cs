using Sholto.Interface.Controller;
using Sholto.App.Performance;
using Sholto.App.SetLists;

namespace Sholto.Host.Stacks;

/// <summary>The input pipeline: the performance buckets the platter commands land on, and the
/// controller's LED adapter.</summary>
public sealed class InputStack(PerformanceStack performance, IControllerFeedback feedback, ISetPlayer? setPlayer) : IDisposable
{
    public PerformanceStack Performance { get; } = performance;
    /// <summary>The controller's LED adapter, already subscribed to the bus.</summary>
    public IControllerFeedback Feedback { get; } = feedback;
    /// <summary>Follows a set list; call <see cref="ISetPlayer.Start"/> after the transition conductor's. Null unless set lists and
    /// phrase transitions are both on.</summary>
    public ISetPlayer? SetPlayer { get; } = setPlayer;

    public void Dispose()
    {
        Performance.Tick.Dispose();
        Performance.PhaseMeter.Dispose();
        Performance.VocalClash.Dispose();
        Performance.Scratch.Dispose();
    }
}
