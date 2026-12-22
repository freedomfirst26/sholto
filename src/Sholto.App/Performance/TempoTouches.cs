using Sholto.App.Decks;

namespace Sholto.App.Performance;

public sealed class TempoTouches(IDecks decks, double tolerance) : ITempoTouches
{
    private readonly IDecks _decks = decks;
    private readonly double _tolerance = tolerance;
    private double _bpm1 = double.NaN, _bpm2 = double.NaN;

    public DateTime LastAt { get; private set; } = DateTime.MinValue;

    public void Track(DateTime now)
    {
        if (Moved(_decks.Deck1.EffectiveBpm, _bpm1) || Moved(_decks.Deck2.EffectiveBpm, _bpm2)) LastAt = now;
        AcceptCurrent();
    }

    public void AcceptCurrent()
    {
        _bpm1 = _decks.Deck1.EffectiveBpm;
        _bpm2 = _decks.Deck2.EffectiveBpm;
    }

    private bool Moved(double bpm, double last) => !double.IsNaN(last) && Math.Abs(bpm - last) > _tolerance;
}
