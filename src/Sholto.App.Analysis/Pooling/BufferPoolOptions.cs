namespace Sholto.App.Analysis.Pooling;

/// <summary>How many idle arrays the pool keeps between loads, and how long one may be.</summary>
public sealed class BufferPoolOptions
{
    /// <summary>Idle arrays kept for the next load. A deck playing stems holds five (the track and four stems); loading the next
    /// track needs one more while the old one still plays, so six covers a load on either deck with room to spare. More keeps more
    /// RAM idle; fewer makes loads allocate again (and the GC pause the audio for it).</summary>
    public int MaxIdleBuffers { get; set; } = 6;

    /// <summary>The longest array kept, in elements: 15 minutes of stereo at the engine rate (about 345 MB of samples). A longer
    /// track still loads, but its arrays go back to the GC when it comes off the deck instead of being held until the app closes,
    /// and they do not make later arrays bigger. Higher keeps long recordings from allocating again; lower holds less RAM.</summary>
    public int MaxPooledLength { get; set; } = 15 * 60 * EngineAudio.SampleRate * 2;
}
