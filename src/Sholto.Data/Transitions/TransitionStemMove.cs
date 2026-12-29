namespace Sholto.Data.Transitions;

/// <summary>How a phrase transition moves the stems the DJ picked. <see cref="Switch"/>: the outgoing deck's go off at the
/// IN marker and the incoming deck's come on at the OUT marker, as if the DJ pressed the stem pads. <see cref="Ride"/>:
/// their levels move evenly from IN to OUT, down on the outgoing deck and up on the incoming one.</summary>
public enum TransitionStemMove
{
    Switch,
    Ride,
}
