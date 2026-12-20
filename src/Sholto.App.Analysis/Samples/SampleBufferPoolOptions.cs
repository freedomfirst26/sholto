namespace Sholto.App.Analysis.Samples;

/// <summary>How many idle sample arrays the pool keeps between loads.</summary>
public sealed class SampleBufferPoolOptions
{
    /// <summary>Idle arrays kept for the next load. A deck playing stems holds five (the track and four stems); loading the next
    /// track needs one more while the old one still plays, so six covers a load on either deck with room to spare. More keeps more
    /// RAM idle; fewer makes loads allocate again (and the GC pause the audio for it).</summary>
    public int MaxIdleBuffers { get; set; } = 6;
}
