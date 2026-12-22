namespace Sholto.Interface.Bench.Channels;

public interface IToneFrameWriter
{
    void Write(Span<float> interleaved, int channels);
}
