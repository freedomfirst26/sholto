namespace Sholto.Data.Surface;

/// <summary>The answer to <see cref="CaptureMainWindow"/>: a PNG and its size in pixels.</summary>
public sealed record WindowPicture(ReadOnlyMemory<byte> Png, int Width, int Height);
