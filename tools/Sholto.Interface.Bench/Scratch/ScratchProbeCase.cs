namespace Sholto.Interface.Bench.Scratch;

/// <summary>One scripted platter wind for <see cref="IScratchProbe"/>: the hand turns the top platter at a steady
/// <paramref name="Rate"/> (a signed multiple of normal speed, negative = backwards) for <paramref name="WindSeconds"/>,
/// sending FLX4 jog messages every <paramref name="MessageIntervalMs"/>, while the app's frame clock ticks every
/// <paramref name="FrameMs"/> and the audio device pulls <paramref name="AudioBufferFrames"/> at a time.</summary>
/// <param name="Name">Label for the report.</param>
/// <param name="Rate">Platter speed, multiples of unity (1 = a 33⅓ rpm record turning at play speed).</param>
/// <param name="WindSeconds">How long the hand winds.</param>
/// <param name="Stems">Play the deck from a stem mix instead of the whole-track buffer.</param>
/// <param name="KeyLock">The deck's Key lock.</param>
/// <param name="Playing">Whether the deck was playing when the platter was grabbed.</param>
/// <param name="TempoPosition">The tempo fader, 0..1 (0.5 = no shift).</param>
/// <param name="MessageIntervalMs">Time between two jog messages from the controller.</param>
/// <param name="FrameMs">Time between two app frames (the performance tick).</param>
/// <param name="AudioBufferFrames">Frames the audio device pulls per callback.</param>
/// <param name="RegripEveryMs">Lift and re-grip the platter every this many milliseconds of winding (0 = one
/// continuous stroke).</param>
/// <param name="RegripGapMs">How long the hand is off the platter (no touch, no ticks) at each re-grip.</param>
/// <param name="JitterMs">Late delivery: each jog message reaches the app thread up to this much late, and each app frame
/// lands up to this much off its 60 Hz slot (seeded, so a run repeats exactly). 0 = a perfect clock.</param>
/// <param name="SideRing">Wind by the side ring (no touch; the controller sends the edge CC) instead of the top.</param>
/// <param name="FlickerEveryMs">The touch sensor drops out for <paramref name="FlickerMs"/> every this many milliseconds
/// while the hand keeps turning (the controller then reports the turn on the edge CC). 0 = a clean sensor.</param>
/// <param name="FlickerMs">Length of one touch-sensor drop-out.</param>
/// <param name="HoldSeconds">After the wind the hand stays on the platter, still, for this long before lifting (0 = it
/// lifts as it stops); the probe then measures how quickly the audio stopped.</param>
public sealed record ScratchProbeCase(
    string Name,
    double Rate,
    double WindSeconds = 2.0,
    bool Stems = false,
    bool KeyLock = false,
    bool Playing = true,
    double TempoPosition = 0.5,
    double MessageIntervalMs = 4.0,
    double FrameMs = 1000.0 / 60.0,
    int AudioBufferFrames = 512,
    double RegripEveryMs = 0,
    double RegripGapMs = 0,
    double JitterMs = 0,
    bool SideRing = false,
    double FlickerEveryMs = 0,
    double FlickerMs = 0,
    double HoldSeconds = 0);
