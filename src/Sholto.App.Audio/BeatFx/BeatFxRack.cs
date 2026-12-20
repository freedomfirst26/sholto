using System.Threading;
using SoundFlow.Structs;

namespace Sholto.App.Audio.BeatFx;

/// <summary>
/// One deck's Beat FX unit on the audio side: a slot in the deck chain (after the pad FX, before the COLOR filter) that
/// holds its own instance of every effect in the <see cref="IBeatFxCatalog"/> and runs the selected one. It never shares
/// state with the pad FX.
///
/// Parameters (<see cref="BeatFxParamIds"/>): Enabled, Select (catalogue index), one Beats row per catalogue entry at
/// <c>BeatsBase + i</c>, and the common Mix (LEVEL/DEPTH). Enabled is forwarded to the selected member only, so switching
/// off lets an echo or reverb tail ring out inside that member.
///
/// Audio thread: changing the selection crossfades from the old member to the new one over 5 ms, then clears the old
/// member (its tail is dropped). Once the unit has been off for <see cref="BeatFxRackOptions.TailSeconds"/> the rack stops
/// working: every member is cleared once and buffers pass through untouched, so a deck whose Beat FX is never switched on
/// sounds bit-identical to one without the rack.
///
/// Track loads (<see cref="DeckEffect.RequestReset"/>) clear the tails but leave the unit on.
/// </summary>
public sealed class BeatFxRack : DeckEffect, ITempoSyncedEffect
{
    // Declick guard, not a DJ-tunable value (matches EffectOutputStage's 5 ms ramp).
    private const double CrossfadeSeconds = 0.005;

    private const int ScratchFrames = 256;

    private readonly DeckEffect[] _members;
    private readonly IEffectDsp[] _memberDsp;
    private readonly Action<double>[] _tempoTargets;
    private readonly BeatFxEntry[] _entries;
    private readonly EffectParam[] _paramTable;
    private readonly long _tailFrames;
    private readonly int _crossfadeFrames;
    private readonly float[] _oldScratch;
    private readonly float[] _newScratch;

    private int _enabled; // 0/1, Volatile-accessed
    private int _target;  // selected member, Volatile-accessed
    private double _bpm = DeckMixer.DefaultBpm;

    // Audio-thread-only.
    private int _active;
    private int _fadingTo = -1;
    private int _fadePos;
    private long _offFrames;
    private bool _idle = true;

    internal BeatFxRack(IEffectOutputStage stage, IReadOnlyList<DeckEffect> members, IBeatFxCatalog catalog, AudioFormat format, BeatFxRackOptions options)
        : base(stage)
    {
        _entries = catalog.Entries.ToArray();
        if (members.Count != _entries.Length)
            throw new ArgumentException($"The rack needs one member per catalogue entry ({_entries.Length}), got {members.Count}.", nameof(members));
        _members = members.ToArray();
        _memberDsp = _members.Cast<IEffectDsp>().ToArray();

        var tempo = new List<Action<double>>(_members.Length);
        foreach (var m in _members)
        {
            if (m is EchoEffect echo) tempo.Add(echo.SetTempo);
            else if (m is ITempoSyncedEffect synced) tempo.Add(synced.SetTempo);
        }
        _tempoTargets = tempo.ToArray();

        var rows = new List<EffectParam>
        {
            new(BeatFxParamIds.Enabled, "Enabled", 0.0, 1.0, 0.0, EffectParamCurve.Boolean),
            new(BeatFxParamIds.Select, "Select", 0.0, _entries.Length - 1, 0.0, EffectParamCurve.Linear),
        };
        for (int i = 0; i < _entries.Length; i++)
        {
            var e = _entries[i];
            rows.Add(new(BeatFxParamIds.BeatsBase + i, e.Id, e.MinBeats, e.MaxBeats, e.DefaultBeats, EffectParamCurve.Linear));
            _members[i].SetParam(1, e.DefaultBeats);
        }
        rows.Add(MixParam);
        _paramTable = rows.ToArray();

        int channels = Math.Max(1, format.Channels);
        _oldScratch = new float[ScratchFrames * channels];
        _newScratch = new float[ScratchFrames * channels];
        _tailFrames = (long)Math.Round(Math.Max(0.0, options.TailSeconds) * format.SampleRate);
        _crossfadeFrames = Math.Max(1, (int)Math.Round(CrossfadeSeconds * format.SampleRate));
        _offFrames = _tailFrames;
    }

    /// <inheritdoc/>
    public override string EffectId => BeatFxParamIds.EffectId;

    /// <inheritdoc/>
    public override ReadOnlySpan<EffectParam> Params => _paramTable;

    /// <summary>The members, in catalogue order. Control thread metadata.</summary>
    public IReadOnlyList<DeckEffect> Members => _members;

    /// <summary>True while the unit is switched on.</summary>
    public bool IsEnabled => Volatile.Read(ref _enabled) != 0;

    /// <summary>The selected catalogue index.</summary>
    public int Selected => Volatile.Read(ref _target);

    /// <inheritdoc/>
    public void SetTempo(double bpm)
    {
        _bpm = bpm > 0 ? bpm : DeckMixer.DefaultBpm;
        var targets = _tempoTargets;
        for (int i = 0; i < targets.Length; i++) targets[i](_bpm);
    }

    /// <inheritdoc/>
    protected override void SetEffectParam(int paramId, double value)
    {
        if (paramId == BeatFxParamIds.Enabled)
        {
            Volatile.Write(ref _enabled, value != 0 ? 1 : 0);
            ForwardEnabled();
        }
        else if (paramId == BeatFxParamIds.Select)
        {
            if (double.IsNaN(value)) return;
            int index = (int)Math.Clamp(Math.Round(value), 0, _members.Length - 1);
            Volatile.Write(ref _target, index);
            ForwardEnabled();
        }
        else
        {
            int i = paramId - BeatFxParamIds.BeatsBase;
            if ((uint)i >= (uint)_members.Length || double.IsNaN(value)) return;
            _members[i].SetParam(1, Math.Clamp(value, _entries[i].MinBeats, _entries[i].MaxBeats));
        }
    }

    private void ForwardEnabled()
    {
        bool on = Volatile.Read(ref _enabled) != 0;
        int target = Volatile.Read(ref _target);
        for (int i = 0; i < _members.Length; i++) _members[i].SetParam(0, on && i == target ? 1 : 0);
    }

    /// <summary>Does nothing: a track load leaves Beat FX on (only the tails are cleared, by
    /// <see cref="ResetState"/>).</summary>
    protected override void ResetControlTargets() { }

    /// <inheritdoc/>
    protected override void ResetState()
    {
        for (int i = 0; i < _memberDsp.Length; i++) _memberDsp[i].ResetState();
        _active = Volatile.Read(ref _target);
        _fadingTo = -1;
        _fadePos = 0;
    }

    /// <inheritdoc/>
    protected override void ProcessBuffer(Span<float> buffer, int channels)
    {
        bool on = Volatile.Read(ref _enabled) != 0;
        int frames = buffer.Length / channels;
        if (!on && _offFrames >= _tailFrames)
        {
            if (!_idle)
            {
                ResetState();
                _idle = true;
            }
            else _active = Volatile.Read(ref _target);
            return;
        }
        _idle = false;
        _offFrames = on ? 0 : _offFrames + frames;

        int target = Volatile.Read(ref _target);
        if (_fadingTo < 0 && target != _active)
        {
            _fadingTo = target;
            _fadePos = 0;
        }

        if (_fadingTo < 0)
        {
            _members[_active].Process(buffer, channels);
            return;
        }

        int chunkFrames = Math.Max(1, _oldScratch.Length / channels);
        int start = 0;
        while (start < frames && _fadingTo >= 0)
        {
            int n = Math.Min(chunkFrames, frames - start);
            var chunk = buffer.Slice(start * channels, n * channels);
            var old = _oldScratch.AsSpan(0, n * channels);
            var next = _newScratch.AsSpan(0, n * channels);
            chunk.CopyTo(old);
            chunk.CopyTo(next);
            _members[_active].Process(old, channels);
            _members[_fadingTo].Process(next, channels);
            for (int i = 0; i < n; i++)
            {
                float t = _fadePos >= _crossfadeFrames ? 1f : (float)_fadePos / _crossfadeFrames;
                if (_fadePos < _crossfadeFrames) _fadePos++;
                int b = i * channels;
                for (int ch = 0; ch < channels; ch++)
                    chunk[b + ch] = old[b + ch] + (next[b + ch] - old[b + ch]) * t;
            }
            start += n;
            if (_fadePos >= _crossfadeFrames)
            {
                _memberDsp[_active].ResetState();
                _active = _fadingTo;
                _fadingTo = -1;
            }
        }
        if (start < frames) _members[_active].Process(buffer[(start * channels)..], channels);
    }

    /// <inheritdoc/>
    public override float ProcessSample(float sample, int channel) => sample; // not on any playback path
}
