namespace Sholto.App.Audio.Timing;

/// <summary>When the audio callback last finished, so a position read can be paired with the moment it was true. A seqlock: the
/// audio thread calls <see cref="Begin"/> before it advances the decks and <see cref="End"/> after; a reader reads
/// <see cref="Sequence"/>, <see cref="Ticks"/>, the position, then <see cref="Sequence"/> again, and trusts the pair only when
/// both sequences are equal and even.</summary>
public interface IAudioCallbackStamp
{
    /// <summary>Odd while a callback is in flight, even between callbacks; changes on every Begin and End.</summary>
    long Sequence { get; }

    /// <summary>Monotonic ticks at the end of the last finished callback.</summary>
    long Ticks { get; }

    /// <summary>Audio thread: a callback starts. Allocates nothing.</summary>
    void Begin();

    /// <summary>Audio thread: the callback finished at <paramref name="ticks"/>. Allocates nothing.</summary>
    void End(long ticks);
}
