namespace Sholto.Interface.Bench.AutoGain;

/// <summary>One track through the auto gain proof.</summary>
/// <param name="Track">The file.</param>
/// <param name="AnalysedLufs">What the app's loudness analyser measured from the decoded track.</param>
/// <param name="GainDb">The auto gain the app applies for it.</param>
/// <param name="OutputLufsOff">ffmpeg's ebur128 reading of the deck's output with auto gain off.</param>
/// <param name="OutputLufsOn">The same with auto gain on.</param>
public sealed record AutoGainTrackResult(string Track, double? AnalysedLufs, double GainDb, double? OutputLufsOff, double? OutputLufsOn);
