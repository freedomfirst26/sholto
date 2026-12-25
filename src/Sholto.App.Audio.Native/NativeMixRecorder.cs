using Sholto.App.Audio.Recording;

namespace Sholto.App.Audio.Native;

/// <summary>The mix recording's tap inside the engine: arming, the two counts, and reading the engine's ring. The ring
/// handed to <see cref="Arm"/> is not written to; the writer thread reads the engine's through it
/// (<see cref="NativeTapRing"/>).</summary>
internal sealed class NativeMixRecorder(NativeEngineSession session) : IMixRecorder, INativeSessionMember
{
    private readonly NativeEngineSession _session = session;
    private bool _armed;
    private ulong _armSeq;
    private long _captured;
    private long _dropped;
    private long _read;

    public long CapturedFrames
    {
        get
        {
            lock (_session.Gate)
            {
                Refresh();
                return _captured;
            }
        }
    }

    public long DroppedFrames
    {
        get
        {
            lock (_session.Gate)
            {
                Refresh();
                return _dropped;
            }
        }
    }

    /// <summary>Frames captured and not yet read.</summary>
    internal int AvailableFrames => (int)Math.Clamp(CapturedFrames - Interlocked.Read(ref _read), 0, int.MaxValue);

    public void Arm(IStereoSampleWriter ring)
    {
        lock (_session.Gate)
        {
            _armed = true;
            _captured = _dropped = 0;
            Interlocked.Exchange(ref _read, 0);
            SendArm(true);
        }
    }

    public void Disarm()
    {
        lock (_session.Gate)
        {
            Refresh();
            _armed = false;
            if (_session.Handle != 0)
                _session.Check(_session.Api.TapArm(_session.Handle, false, out _), "recording off");
        }
    }

    /// <summary>Recording thread. Floats read, a multiple of 2.</summary>
    internal int Read(Span<float> stereo)
    {
        lock (_session.Gate)
        {
            // Until the engine has taken the order the ring still holds what was there before.
            if (_session.Handle == 0 || !Applied()) return 0;
            if (_session.Api.ReadTap(_session.Handle, stereo, out var frames) != NativeMethods.SH_OK) return 0;
            Interlocked.Add(ref _read, frames);
            return frames * 2;
        }
    }

    void INativeSessionMember.Capture() => Refresh();

    void INativeSessionMember.Replay()
    {
        // The new engine's counts start at 0; what the old one recorded is in the file already.
        _armSeq = 0;
        if (_armed) SendArm(true);
    }

    private void SendArm(bool on)
    {
        // Not the applied number until the engine has one of its own: no engine, or refused.
        _armSeq = ulong.MaxValue;
        if (_session.Handle == 0) return;
        if (_session.Check(_session.Api.TapArm(_session.Handle, on, out var seq), "recording on")) _armSeq = seq;
    }

    private bool Applied() => _session.Api.ReadEngine(_session.Handle).AppliedSeq >= _armSeq;

    private void Refresh()
    {
        if (!_armed || _session.Handle == 0) return;
        var state = _session.Api.ReadEngine(_session.Handle);
        if (state.AppliedSeq < _armSeq) return;
        _captured = state.TapCapturedFrames;
        _dropped = state.TapDroppedFrames;
    }
}
