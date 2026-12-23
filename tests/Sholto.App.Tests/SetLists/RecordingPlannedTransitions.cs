using Sholto.App.Transitions;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.SetLists;

/// <summary>A transition port that records what it is asked and stands where the test puts it.</summary>
internal sealed class RecordingPlannedTransitions : IPlannedTransitions
{
    private int _toDeck = -1;

    public TransitionStage Stage { get; set; } = TransitionStage.Idle;

    public TransitionRefusal Why { get; set; }

    /// <summary>Where an accepted Arm goes: Armed, or Refused to say no.</summary>
    public TransitionStage OnArm { get; set; } = TransitionStage.Armed;

    public List<(int ToDeck, PlannedJoin Join)> Armed { get; } = [];

    public List<int> Cancelled { get; } = [];

    public void Arm(int toDeck, PlannedJoin join)
    {
        Armed.Add((toDeck, join));
        _toDeck = toDeck;
        Stage = OnArm;
    }

    public void Cancel(int toDeck)
    {
        Cancelled.Add(toDeck);
        if (toDeck == _toDeck && Stage is TransitionStage.Armed or TransitionStage.PreRoll) Stage = TransitionStage.Cancelled;
    }
}
