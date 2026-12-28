namespace Sholto.Interface.Bench.Rendering;

/// <summary>The shape of rendered audio: interleaved 32-bit float.</summary>
public sealed record BenchFormat(int SampleRate, int Channels);
