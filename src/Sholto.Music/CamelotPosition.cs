namespace Sholto.Music;

/// <summary>A key's place on the Camelot wheel. How far apart two keys are is shared; whether that counts as a mix is
/// not: the library's outline and the Glance score judge the same distance differently on purpose.</summary>
/// <param name="Number">1 to 12, the numeric part of a Camelot code ("8" in "8B").</param>
public readonly record struct CamelotPosition(int Number)
{
    private const int Positions = 12;

    /// <summary>Steps to <paramref name="other"/> the short way round, 0 to 6; 12 and 1 are neighbours.</summary>
    public int StepsTo(CamelotPosition other)
    {
        int apart = Math.Abs(Number - other.Number);
        return Math.Min(apart, Positions - apart);
    }
}
