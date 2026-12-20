namespace Sholto.App.Dsp;

/// <summary>
/// Flushes decaying filter and delay-line state to zero before it turns subnormal. .NET does not set the CPU's
/// flush-to-zero mode, and on Intel every multiply with a subnormal operand costs around a hundred cycles, so a
/// filter ringing out into silence (or an echo tail: 0.55 x the smallest subnormal rounds back to it, forever)
/// would otherwise make every following buffer slow. <see cref="FlushBelow"/> is about -400 dBFS: far under
/// anything audible and far above the subnormal range (below 1.2e-38).
/// </summary>
public static class DenormalExtensions
{
    /// <summary>Magnitude under which state is treated as silence and set to exactly zero.</summary>
    public const float FlushBelow = 1e-20f;

    /// <summary>The value, or exactly zero when its magnitude is under <see cref="FlushBelow"/>.</summary>
    public static float FlushDenormal(this float value) => MathF.Abs(value) < FlushBelow ? 0f : value;

    /// <summary>Sets every value in <paramref name="state"/> whose magnitude is under <see cref="FlushBelow"/> to zero.</summary>
    public static void FlushDenormals(this Span<float> state)
    {
        for (int i = 0; i < state.Length; i++)
            if (MathF.Abs(state[i]) < FlushBelow) state[i] = 0f;
    }
}
