using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>Holds no audio: it has a length, and notes where SoundFlow's player seeks to.</summary>
internal sealed class RecordingSeekProvider(int length) : ISoundDataProvider
{
    private readonly int _length = length;

    public int Position { get; private set; }
    public int Length => _length;
    public bool CanSeek => true;
    public SampleFormat SampleFormat => SampleFormat.F32;
    public int SampleRate => 48000;
    public bool IsDisposed { get; private set; }
    public SoundFormatInfo? FormatInfo => null;
    public event EventHandler<EventArgs>? EndOfStreamReached { add { } remove { } }
    public event EventHandler<PositionChangedEventArgs>? PositionChanged { add { } remove { } }
    public int ReadBytes(Span<float> buffer) => 0;
    public void Seek(int offset) => Position = offset;
    public void Dispose() => IsDisposed = true;
}
