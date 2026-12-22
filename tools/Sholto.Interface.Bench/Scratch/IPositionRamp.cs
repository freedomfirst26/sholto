namespace Sholto.Interface.Bench.Scratch;

public interface IPositionRamp
{
    float[] Build(int frames);

    double[] Decode(IReadOnlyList<float> output, int frames);
}
