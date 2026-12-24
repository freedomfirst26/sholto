using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="IDeckAutomation"/>
public sealed class DeckAutomation(IDeckSession deck) : IDeckAutomation
{
    private const double Open = 1.0;
    private const int EqBands = 3;
    private const int StemGroups = 3;

    private readonly IDeckSession _deck = deck;

    public void SetGain(double gain) => _deck.AutomationGain = gain;

    public void SetEqCap(int band, double cap) => _deck.Effects.SetEqCap(band, cap);

    public void SetStemCap(int group, double cap) => _deck.Stems.SetStemGroupCap(group, cap);

    public void ReleaseEq(int band) => SetEqCap(band, Open);

    public void ReleaseStem(int group) => SetStemCap(group, Open);

    public void ReleaseAll()
    {
        for (int band = 0; band < EqBands; band++) ReleaseEq(band);
        for (int group = 0; group < StemGroups; group++) ReleaseStem(group);
        SetGain(Open);
    }
}
