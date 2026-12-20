namespace Sholto.App.Analysis.Analyzers.Vocals;

/// <summary>What <see cref="IVocalRegionMeter"/> found in one region: how loud the vocal stem is against the whole
/// track there (median dB over frames; 0 is equal, negative is quieter) and the share of frames that are pitched.</summary>
public readonly record struct VocalRegionMeasure(double VocalToMixDb, double VoicedFraction);
