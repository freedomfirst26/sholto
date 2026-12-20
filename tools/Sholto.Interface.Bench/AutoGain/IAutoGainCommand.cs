namespace Sholto.Interface.Bench.AutoGain;

public interface IAutoGainCommand
{
    /// <summary>`autogain --track a --track2 b --out-dir d [--duration 20]`: measures each track with the app's loudness
    /// analyser, plays it through a real deck (TRIM at centre) with auto gain off and then on, renders each to a WAV and
    /// measures it with ffmpeg's ebur128 filter. Prints JSON; exits 0 when the two tracks land within 1 LU with auto
    /// gain on.</summary>
    int Run(string[] args);
}
