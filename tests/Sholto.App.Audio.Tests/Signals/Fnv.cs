namespace Sholto.App.Audio.Tests.Signals;

/// <summary>64-bit FNV-1a hash over the bits of a stream of floats: one changed bit changes the value.</summary>
internal sealed class Fnv : IOutputSink
{
    public ulong Value { get; private set; } = 14695981039346656037UL;

    public void Add(float sample)
    {
        int v = BitConverter.SingleToInt32Bits(sample);
        for (int b = 0; b < 4; b++)
        {
            Value ^= (byte)(v >> (8 * b));
            Value *= 1099511628211UL;
        }
    }
}
