namespace Sholto.Data;

/// <summary>The headphones MIX moved: 0 (only the cue in the phones) to 1 (only the master). State.</summary>
public readonly record struct HeadphoneMixChanged(double Position) : IStateEvent
{
    public int Slot => 0;
}
