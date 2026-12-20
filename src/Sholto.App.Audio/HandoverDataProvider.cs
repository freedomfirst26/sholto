using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;

namespace Sholto.App.Audio;

/// <summary>The data provider a deck's <c>SoundPlayer</c> reads for the whole life of a loaded track. Switching to stems hands the
/// player a new provider through here as one reference swap, made by the audio thread itself at the start of its next read, at
/// the exact sample the old provider had reached. Before this the switch removed the old player from the deck mixer and added a
/// new one, and a callback landing between the two played a buffer of silence; and the new player was seeked, which faded in.
/// Nothing here allocates on the audio thread.</summary>
internal sealed class HandoverDataProvider(ISoundDataProvider initial) : ISoundDataProvider
{
    private ISoundDataProvider _current = initial;
    private IHandoverTarget? _pending;
    private ISoundDataProvider? _retired;

    /// <summary>The provider being read now.</summary>
    public ISoundDataProvider Current => Volatile.Read(ref _current);

    /// <summary>App thread: queue <paramref name="next"/> to take over. With <paramref name="now"/> (the deck is not playing, so
    /// the audio thread is not reading) the swap happens here and then; otherwise on the audio thread's next read.</summary>
    public void HandOverTo(IHandoverTarget next, bool now)
    {
        var superseded = Interlocked.Exchange(ref _pending, next);
        superseded?.Dispose();
        if (now) ApplyPending();
    }

    private void ApplyPending()
    {
        var next = Interlocked.Exchange(ref _pending, null);
        if (next is null) return;
        var old = Volatile.Read(ref _current);
        next.StartAt(old.Position);
        Volatile.Write(ref _current, next);
        // Disposed with this provider (the old one may still be mid-read on the audio thread when the app thread swaps).
        var earlier = Interlocked.Exchange(ref _retired, old);
        earlier?.Dispose();
    }

    public int ReadBytes(Span<float> buffer)
    {
        if (Volatile.Read(ref _pending) is not null) ApplyPending();
        return Volatile.Read(ref _current).ReadBytes(buffer);
    }

    public int Position => Current.Position;
    public int Length => Current.Length;
    public bool CanSeek => Current.CanSeek;
    public SampleFormat SampleFormat => Current.SampleFormat;
    public int SampleRate => Current.SampleRate;
    public bool IsDisposed => Current.IsDisposed;
    public SoundFormatInfo? FormatInfo => Current.FormatInfo;

    // Nothing subscribes to a deck provider's events (SoundPlayer does not); these exist for the interface only.
    public event EventHandler<EventArgs>? EndOfStreamReached { add { } remove { } }
    public event EventHandler<PositionChangedEventArgs>? PositionChanged { add { } remove { } }

    public void Seek(int offset) => Current.Seek(offset);

    public void Dispose()
    {
        Interlocked.Exchange(ref _pending, null)?.Dispose();
        Interlocked.Exchange(ref _retired, null)?.Dispose();
        try { Current.Dispose(); } catch { /* best-effort, as TrackLoading always did */ }
    }
}
