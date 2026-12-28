namespace Sholto.Interface.Bench.Soak;

/// <summary>One deck's generated audio: its track, and its drums, vocals, bass and other stems.</summary>
public sealed record SoakDeckTracks(float[] Track, float[][] Stems);
