using System.Runtime.InteropServices;

namespace Sholto.App.Audio.Tests.Pooling;

/// <summary>Raw float samples as a pipe hands them over: at most <paramref name="chunkBytes"/> per read, which need not end on a
/// whole sample. Remembers the largest read asked for.</summary>
internal sealed class RecordingSampleStream(float[] samples, int chunkBytes) : Stream
{
    private readonly byte[] _bytes = MemoryMarshal.AsBytes(samples.AsSpan()).ToArray();
    private readonly int _chunkBytes = chunkBytes;
    private int _position;

    public int LargestRequest { get; private set; }

    public override int Read(Span<byte> buffer)
    {
        LargestRequest = Math.Max(LargestRequest, buffer.Length);
        int count = Math.Min(Math.Min(buffer.Length, _chunkBytes), _bytes.Length - _position);
        _bytes.AsSpan(_position, count).CopyTo(buffer);
        _position += count;
        return count;
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
