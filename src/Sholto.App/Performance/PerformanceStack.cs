using Sholto.App.Transitions;
using Sholto.App.VocalClash;

namespace Sholto.App.Performance;

/// <summary>The performance buckets, built together over one jog-recency instance.</summary>
public sealed class PerformanceStack(
    IPlatter platter, IScratchEngine scratch, IMagnetSnap magnet, IPerformanceTick tick, IPhaseMeter phaseMeter, IVocalClashMonitor vocalClash,
    ITransitionConductor transition, ITransitionSettingsStore transitionSettings, IPlannedJoins plannedJoins)
{
    public IPlatter Platter { get; } = platter;
    public IScratchEngine Scratch { get; } = scratch;
    public IMagnetSnap Magnet { get; } = magnet;
    /// <summary>The frame run; call <see cref="IPerformanceTick.Start"/> once the app is wired.</summary>
    public IPerformanceTick Tick { get; } = tick;
    /// <summary>The phase meter's frame; call <see cref="IPhaseMeter.Start"/> next to <see cref="Tick"/>.</summary>
    public IPhaseMeter PhaseMeter { get; } = phaseMeter;
    /// <summary>The vocal-clash forecast; call <see cref="IVocalClashMonitor.Start"/> next to <see cref="PhaseMeter"/>.</summary>
    public IVocalClashMonitor VocalClash { get; } = vocalClash;
    /// <summary>The phrase transition (SHIFT + PLAY); call <see cref="ITransitionConductor.Start"/> after <see cref="VocalClash"/>.</summary>
    public ITransitionConductor Transition { get; } = transition;
    /// <summary>The phrase transition's length and stems; the transition editor changes it.</summary>
    public ITransitionSettingsStore TransitionSettings { get; } = transitionSettings;
    /// <summary>Where a followed set list leaves its next join, for when the DJ queues it. Empty while set lists are off.</summary>
    public IPlannedJoins PlannedJoins { get; } = plannedJoins;
}
