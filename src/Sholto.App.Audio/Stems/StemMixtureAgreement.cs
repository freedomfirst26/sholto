namespace Sholto.App.Audio.Stems;

/// <summary>How well the sum of a track's stems matches the track.</summary>
/// <param name="Agrees">Whether the stems may be subtracted from the track.</param>
/// <param name="LeftoverDb">What is left of the track when the stems are subtracted, in dB against the track.</param>
/// <param name="LevelDb">How much louder the track is than the stems' sum, in dB.</param>
/// <param name="LagFrames">How many frames later than the track the stems are; only looked for when they do not agree.</param>
public readonly record struct StemMixtureAgreement(bool Agrees, double LeftoverDb, double LevelDb, int LagFrames);
