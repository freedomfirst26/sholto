namespace Sholto.App.Analysis.Stems;

/// <summary>What each stem was divided by to fit a 16-bit file; 1 for a stem that fitted.</summary>
public sealed record StemDivisors(float Drums, float Bass, float Other, float Vocals)
{
    /// <summary>Every divisor is a usable number: a missing one reads as 0.</summary>
    public bool AreValid => IsValid(Drums) && IsValid(Bass) && IsValid(Other) && IsValid(Vocals);

    private bool IsValid(float divisor) => float.IsFinite(divisor) && divisor >= 1f;
}
