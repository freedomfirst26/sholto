namespace Sholto.Architecture.Tests;

/// <summary>A planted break for <see cref="PrimaryConstructorTests"/>: <c>size</c> is used in a member and never stored.</summary>
public sealed class CapturesItsParameter(int size)
{
    public int Double() => size * 2;
}
