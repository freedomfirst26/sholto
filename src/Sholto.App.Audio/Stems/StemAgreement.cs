namespace Sholto.App.Audio.Stems;

/// <summary>How well a track and the sum of its stems agree.</summary>
/// <param name="LevelErrorDb">The part of the leftover (track minus stems) that is only stems at the wrong level, against the track.</param>
/// <param name="LeftoverDb">The whole leftover, against the track.</param>
/// <param name="LagFrames">Where the leftover is smallest: how many frames late the stems are (0: in time).</param>
/// <param name="TimingGainDb">How much smaller the leftover gets with the stems slid there.</param>
public readonly record struct StemAgreement(double LevelErrorDb, double LeftoverDb, int LagFrames, double TimingGainDb);
