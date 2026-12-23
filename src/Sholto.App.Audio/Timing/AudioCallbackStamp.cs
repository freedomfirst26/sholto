using System.Threading;

namespace Sholto.App.Audio.Timing;

/// <summary>The live <see cref="IAudioCallbackStamp"/>: two fields with Volatile access, written by the audio thread only.</summary>
public sealed class AudioCallbackStamp : IAudioCallbackStamp
{
    private long _sequence;
    private long _ticks;

    public long Sequence => Volatile.Read(ref _sequence);

    public long Ticks => Volatile.Read(ref _ticks);

    public void Begin() => Volatile.Write(ref _sequence, _sequence + 1);

    public void End(long ticks)
    {
        Volatile.Write(ref _ticks, ticks);
        Volatile.Write(ref _sequence, _sequence + 1);
    }
}
