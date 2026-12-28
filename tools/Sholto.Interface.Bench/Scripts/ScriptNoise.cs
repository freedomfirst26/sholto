namespace Sholto.Interface.Bench.Scripts;

/// <summary>The script format's noise generator: 32-bit xorshift, each value in [-1, 1).</summary>
internal sealed class ScriptNoise(uint seed)
{
    private uint _state = unchecked(seed * 2654435761u + 1u) is var s && s != 0 ? s : 1u;

    public float Next()
    {
        uint s = _state;
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        _state = s;
        return (float)((int)(s >> 8) - 8388608) / 8388608f;
    }
}
