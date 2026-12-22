namespace Sholto.App.Dsp;

public static class DecibelExtensions
{
    private const double DbPerAmplitudeDecade = 20.0;

    public static double DbToGain(this double db) => Math.Pow(10.0, db / DbPerAmplitudeDecade);
}
