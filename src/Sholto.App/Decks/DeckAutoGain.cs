using Microsoft.Extensions.Options;
using Sholto.App.Audio.Effects;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;

namespace Sholto.App.Decks;

/// <inheritdoc cref="IDeckAutoGain"/>
/// <remarks>The gain rides on the TRIM effect's auto gain parameter, so it sits at the deck (trim) stage, ahead of the
/// EQ and the channel fader, and multiplies under the knob. A new load resets the deck to 0 dB until the new track's
/// analysis arrives (from the database that is at once; a fresh analysis takes as long as the beat grid), so a loud
/// track is never played at the previous quiet track's boost.</remarks>
public sealed class DeckAutoGain : IDeckAutoGain
{
    private readonly IDecks _decks;
    private readonly IAutoGainLevel _level;
    private readonly IEventPublisher _publisher;
    // Last state published per deck, so a repeat (BasicReady also fires for a grid nudge) publishes nothing.
    private readonly DeckAutoGainChanged?[] _published = new DeckAutoGainChanged?[IDecks.Count];

    public DeckAutoGain(IDecks decks, IAutoGainLevel level, IEventPublisher publisher, IOptions<AutoGainOptions> options)
    {
        _decks = decks;
        _level = level;
        _publisher = publisher;
        On = options.Value.OnByDefault;
    }

    public bool On { get; private set; }

    public event Action<bool>? Chosen;

    public void Start()
    {
        for (int deck = 0; deck < IDecks.Count; deck++)
        {
            int index = deck;
            _decks.DeckFor(index).Changed += change => OnDeckChanged(index, change);
        }
        _publisher.Publish(new AutoGainChanged(On));
        ApplyAll();
    }

    public void Handle(in SetAutoGain command)
    {
        if (Apply(command.On)) Chosen?.Invoke(On);
    }

    public void Restore(bool on) => Apply(on);

    private bool Apply(bool on)
    {
        if (on == On) return false;
        On = on;
        _publisher.Publish(new AutoGainChanged(On));
        ApplyAll();
        return true;
    }

    private void OnDeckChanged(int deck, DeckChange change)
    {
        if (change is DeckChange.BasicReady or DeckChange.AnalysisReset) ApplyDeck(deck);
    }

    private void ApplyAll()
    {
        for (int deck = 0; deck < IDecks.Count; deck++) ApplyDeck(deck);
    }

    private void ApplyDeck(int deck)
    {
        var session = _decks.DeckFor(deck);
        double? loudness = session.Analysis.Basic?.LoudnessLufs;
        bool applied = On && loudness is not null;
        double gainDb = applied ? _level.GainDbFor(loudness!.Value) : 0.0;
        session.Effects.SetParam(TrimEffect.EffectKey, TrimEffect.AutoGainParamId, gainDb);

        var state = new DeckAutoGainChanged(deck, applied, gainDb, loudness);
        if (_published[deck] == state) return;
        _published[deck] = state;
        _publisher.Publish(state);
    }
}
