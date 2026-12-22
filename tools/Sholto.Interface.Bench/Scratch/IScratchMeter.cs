namespace Sholto.Interface.Bench.Scratch;

public interface IScratchMeter
{
    ScratchProbeResult Measure(ScratchProbeCase wind, IReadOnlyList<float> output, double[] position, int sampleRate,
        int from, int to, int? stopFrom);
}
