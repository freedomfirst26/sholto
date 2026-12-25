using Sholto.App.Audio.Timing;

namespace Sholto.App.Audio.Native;

/// <summary>The engine's callback stamp, read from its state block. The engine writes it, so <see cref="Begin"/> and
/// <see cref="End"/> do nothing.</summary>
internal sealed class NativeCallbackStamp(NativeEngineSession session) : IAudioCallbackStamp
{
    private readonly NativeEngineSession _session = session;

    public long Sequence
    {
        get
        {
            lock (_session.Gate) return _session.Handle == 0 ? 0 : _session.Api.ReadStampSequence(_session.Handle);
        }
    }

    public long Ticks
    {
        get
        {
            lock (_session.Gate) return _session.Handle == 0 ? 0 : _session.Api.ReadStampTicks(_session.Handle);
        }
    }

    public void Begin()
    {
    }

    public void End(long ticks)
    {
    }
}
