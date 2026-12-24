namespace Sholto.App.Transitions;

/// <summary>What a transition may do to one deck's sound: take some away, and give it back. The DJ's own values are never
/// written. EQ bands: 0 low, 1 mid, 2 high; stem groups: 0 drums, 1 vocals, 2 instrumental.</summary>
public interface IDeckAutomation
{
    void SetGain(double gain);

    void SetEqCap(int band, double cap);

    void SetStemCap(int group, double cap);

    /// <summary>The band's cap back to 1.</summary>
    void ReleaseEq(int band);

    /// <summary>The group's cap back to 1.</summary>
    void ReleaseStem(int group);

    /// <summary>Gain 1 and every cap 1: the deck plays exactly what the DJ set.</summary>
    void ReleaseAll();
}
