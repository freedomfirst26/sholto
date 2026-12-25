namespace Sholto.Interface.Bench.Soak;

/// <summary>What the control script remembers about one deck.</summary>
internal sealed class SoakDeckState
{
    public float Speed { get; set; } = 1f;
    public bool KeyLock { get; set; }
    public bool Looping { get; set; }
    public float[] StemGains { get; } = [1f, 1f, 1f, 1f];

    /// <summary>The effect being held on, or null.</summary>
    public string? Held { get; set; }
}
