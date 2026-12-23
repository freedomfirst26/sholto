using System.Threading;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Tempo;
using Sholto.App.Dsp;
using Sholto.Data.Effects;
using SoundFlow.Structs;

namespace Sholto.App.Audio.BeatFx;

/// <summary>
/// Per-deck beat-repeat / roll: while engaged, captures a beat-synced slice of
/// the track on the first pass through it and then loops that slice until
/// released, at which point the live signal (which has kept advancing the
/// whole time — this effect never touches the playhead) is faded back in.
/// That fade-in IS the "catch-up": nothing needs to seek anywhere, because the
/// underlying player never stopped, so the dry signal already reflects
/// "where the playhead would have been".
///
/// Modeled directly on <see cref="EchoEffect"/>'s lock-free pattern: UI/MIDI
/// threads write target state via <see cref="SetEnabled"/> / <see cref="Beats"/>
/// / <see cref="SetTempo"/>; the audio thread reads it once per buffer via
/// <c>Volatile.Read</c>. The capture buffer is a fixed-capacity array per
/// channel, allocated once at construction, sized for the slowest tempo /
/// longest roll this effect supports — no allocation in <see cref="ProcessBuffer"/>.
///
/// Mix 0 is dry out while capture and hold keep running.
/// The press/release ramp snaps onto 0 or 1 (<see cref="SmoothingExtensions.SmoothToward"/>), so released it
/// is exactly dry instead of carrying a subnormal repeat gain.
/// </summary>
public sealed class BeatRepeatEffect : BeatSyncedEffect
{
    /// <inheritdoc/>
    public override string EffectId => DeckEffectIds.Roll;

    // Roll length. The default is a 16th-note style stutter.
    private const double MinBeats = 0.0625, MaxBeats = 4, DefaultBeats = 0.25;

    // Ring/capture buffer sized generously (4 s per channel) so even the
    // longest roll (2 beats) at a slow track (30 BPM: 2 beats = 4 s) fits —
    // same worst-case reasoning as EchoEffect's CapacitySeconds.
    private const double CapacitySeconds = 4.0;

    private readonly int _sampleRate;
    private readonly int _capacityFrames;
    // One capture buffer per channel — keeps left/right fully independent.
    private readonly float[][] _captureLine;

    // The on/off switch ramped over ~5ms so a press/release mid-buffer
    // doesn't click. Also doubles as the dry/wet crossfade that makes
    // release sound like a catch-up rather than a jump.
    private float _repeatGain;
    private readonly float _gainAlpha;

    // Target roll length in samples — recomputed by OnTimingChanged, read
    // lock-free. Taken into _activePeriod on each press, and again whenever it changes
    // mid-hold (a BEAT arrow press), which restarts the capture at the new length.
    private int _periodSamples;

    // Audio-thread-owned state (ProcessBuffer only).
    private bool _wasEnabled;
    private int _activePeriod = 1;
    private int _phase;
    private bool _capturing;

    private readonly ITempoMath _tempoMath;

    internal BeatRepeatEffect(AudioFormat format, ITempoMath tempoMath, IEffectOutputStage outputStage)
        : base(outputStage, MinBeats, MaxBeats, DefaultBeats)
    {
        _tempoMath = tempoMath;
        _sampleRate = format.SampleRate;
        int channels = Math.Max(1, format.Channels);

        _capacityFrames = (int)(_sampleRate * CapacitySeconds);
        _captureLine = new float[channels][];
        for (int c = 0; c < channels; c++) _captureLine[c] = new float[_capacityFrames];

        // ~5 ms one-pole ramp — same shape/tau as EchoEffect's input-gain ramp.
        _gainAlpha = _tempoMath.FiveMsGainAlpha(_sampleRate);

        OnTimingChanged(); // sane default so a period exists even before the first press
    }

    /// <inheritdoc/>
    protected override void OnTimingChanged()
    {
        int samples = _tempoMath.BeatsToSamples(Beats, Bpm, _sampleRate, _capacityFrames);
        Volatile.Write(ref _periodSamples, samples);
    }

    /// <inheritdoc/>
    protected override void ResetState()
    {
        _repeatGain = 0f;
        _wasEnabled = false;
        _phase = 0;
        _capturing = false;
        _activePeriod = 1;
        foreach (var line in _captureLine) Array.Clear(line);
    }

    protected override void ProcessBuffer(Span<float> buffer, int channels)
    {
        bool onTarget = IsOn;
        float targetGain = onTarget ? 1f : 0f;
        float gain = _repeatGain;
        int lineCount = _captureLine.Length;
        int activePeriod = _activePeriod;
        int phase = _phase;
        bool capturing = _capturing;
        bool wasEnabled = _wasEnabled;

        int frames = buffer.Length / channels;
        for (int i = 0; i < frames; i++)
        {
            if (onTarget && !wasEnabled)
            {
                // Rising edge: freeze this hold's period and start a fresh capture.
                activePeriod = Math.Clamp(Volatile.Read(ref _periodSamples), 1, _capacityFrames - 1);
                phase = 0;
                capturing = true;
            }
            else if (onTarget && wasEnabled)
            {
                // Held: a changed length (BEAT arrows) retimes the running roll by re-capturing at the new period.
                int target = Math.Clamp(Volatile.Read(ref _periodSamples), 1, _capacityFrames - 1);
                if (target != activePeriod)
                {
                    activePeriod = target;
                    phase = 0;
                    capturing = true;
                }
            }
            wasEnabled = onTarget;

            gain = gain.SmoothToward(targetGain, _gainAlpha);

            int baseIdx = i * channels;
            int chCount = Math.Min(channels, lineCount);
            for (int ch = 0; ch < chCount; ch++)
            {
                var line = _captureLine[ch];
                float input = buffer[baseIdx + ch];
                float repeated;
                if (capturing)
                {
                    line[phase] = input;
                    repeated = input;
                }
                else
                {
                    repeated = line[phase];
                }

                buffer[baseIdx + ch] = input * (1f - gain) + repeated * gain;
            }

            phase++;
            if (phase >= activePeriod) { phase = 0; capturing = false; }

            // Next frame's onTarget is re-read fresh below (buffer loop),
            // but since Process handles a whole buffer per Volatile.Read for
            // efficiency (matching EchoEffect), re-check per-frame only for
            // the rising-edge test — onTarget itself is fixed for this call.
        }

        _repeatGain = gain;
        _activePeriod = activePeriod;
        _phase = phase;
        _capturing = capturing;
        _wasEnabled = wasEnabled;
    }
}
