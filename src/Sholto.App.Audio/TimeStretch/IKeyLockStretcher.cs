namespace Sholto.App.Audio.TimeStretch;

/// <summary>Plays a source at a speed other than 1x without changing its pitch (Key lock). Random access:
/// each grain is read from the source near a nominal playhead that advances by exactly the speed per output
/// frame, so the playhead means what it means on the vinyl path (no latency, no drift). One per deck; used
/// on the audio thread only.</summary>
public interface IKeyLockStretcher
{
    /// <summary>Fills <paramref name="output"/> (interleaved stereo). The nominal playhead
    /// <paramref name="positionFrames"/> (frames, fractional) advances by a speed that moves linearly from
    /// <paramref name="startSpeed"/> to <paramref name="endSpeed"/> across the output, with the same
    /// per-frame step as the providers' ramps. Returns the frames written: fewer than requested only when the
    /// playhead reaches <c>FrameCount - 1</c>, and 0 once it is there. Allocation-free.</summary>
    int Render(IGrainSource source, Span<float> output, ref double positionFrames, float startSpeed, float endSpeed);

    /// <summary>Forgets the previous grain and any output already made from it (after a seek or a mode
    /// switch): the next output comes straight from the source at the playhead.</summary>
    void Reset();
}
