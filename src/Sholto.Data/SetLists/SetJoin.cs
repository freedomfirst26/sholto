using Sholto.Data.Transitions;

namespace Sholto.Data.SetLists;

/// <summary>The join between two neighbours in a set, read against today's grids. Bars count from 0, the first downbeat.
/// A join nobody planned has <see cref="LengthBars"/> 0 and State Unplanned (or NeedsAnalysis, SongMissing).</summary>
public sealed record SetJoin(Guid FromEntryId, Guid ToEntryId, JoinState State)
{
    /// <summary>The bar the outgoing song leaves on.</summary>
    public int FromBar { get; init; }

    /// <summary>The bar the incoming song enters on.</summary>
    public int ToBar { get; init; }

    /// <summary>The bars from IN to OUT; with the length on Auto, what Auto gives these two songs on these bars.</summary>
    public int LengthBars { get; init; }

    /// <summary>What the phrase transition starts from when the DJ queues this join: its length and stems.</summary>
    public TransitionSettings Settings { get; init; }
    public string Note { get; init; } = "";

    /// <summary>How far the incoming song's tempo is shifted to match.</summary>
    public double? TempoChangePercent { get; init; }

    /// <summary>Null when either song's vocals are not known.</summary>
    public bool? VocalsOverlap { get; init; }
    public bool LeavesOnPhraseLine { get; init; }
    public bool EntersOnPhraseLine { get; init; }
}
