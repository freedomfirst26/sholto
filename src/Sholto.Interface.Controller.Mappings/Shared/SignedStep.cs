namespace Sholto.Interface.Controller.Mappings.Shared;

/// <summary>A wheel or endless knob that sends its movement as a signed 7-bit number: 1 and up one way (clockwise),
/// 127 and down the other.</summary>
public sealed class SignedStep
{
    private const int FirstNegative = 64;
    private const int Range = 128;

    public int ToDelta(int value) => value < FirstNegative ? value : value - Range;
}
