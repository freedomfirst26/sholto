using Sholto.Data.BeatFx;

namespace Sholto.App.BeatFx;

/// <summary>The one Beat FX unit: the selected effect, each effect's beats, the level, on/off and the channel. Every change
/// reaches the decks' <c>beatfx</c> racks and is published as <see cref="BeatFxChanged"/>.</summary>
public interface IBeatFxUnit
{
    /// <summary>Switch on if off, off if on (FX ON/OFF).</summary>
    void Toggle();

    /// <summary>Move the selected effect by <paramref name="steps"/> through the catalogue, wrapping at both ends.</summary>
    void StepSelect(int steps);

    /// <summary>Set the wet/dry level, clamped to 0..1; NaN is ignored.</summary>
    void SetLevel(double level);

    /// <summary>Move the level by <paramref name="steps"/> level steps, clamped to 0..1.</summary>
    void NudgeLevel(int steps);

    /// <summary>Play on <paramref name="channel"/>.</summary>
    void SetChannel(BeatFxChannel channel);

    /// <summary>Deck 1 → deck 2 → both → deck 1.</summary>
    void CycleChannel();

    /// <summary>Double (+1) or halve (-1) the selected effect's beats per step, clamped to its range.</summary>
    void StepBeats(int steps);

    /// <summary>Send the current state to the racks and publish it, without taking the BEAT arrows.</summary>
    void Announce();
}
