using Sholto.Data.Messaging;

namespace Sholto.Data.BeatFx;

/// <summary>The Beat FX unit's state changed: the selected effect (<see cref="EffectId"/> "echo", "reverb", "flanger" or
/// "filter", shown as <see cref="EffectName"/>, at <see cref="Index"/> of <see cref="Count"/> in the catalogue), its length
/// in <see cref="Beats"/>, the wet/dry <see cref="Level"/> (0..1), whether it is <see cref="On"/>, and the
/// <see cref="Channel"/> it plays on. State; the unit is a singleton, so <see cref="Slot"/> is 0.</summary>
public readonly record struct BeatFxChanged(
    string EffectId,
    string EffectName,
    int Index,
    int Count,
    double Beats,
    double Level,
    bool On,
    BeatFxChannel Channel) : IStateEvent
{
    public int Slot => 0;
}
