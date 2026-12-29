using Microsoft.Extensions.Options;
using Sholto.App.Audio.Effects;
using Sholto.Data.Effects;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Timing;

namespace Sholto.App.Decks;

/// <inheritdoc cref="IDeckAutoGain"/>
/// <remarks>The gain rides on the TRIM effect's auto gain parameter, so it sits at the deck (trim) stage, ahead of the
/// EQ and the channel fader, and multiplies under the knob. A new load resets the deck to 0 dB until the new track's
/// analysis arrives (from the database that is at once; a fresh analysis takes as long as the beat grid), so a loud
/// track is never played at the previous quiet track's boost.
/// <para>PLAY starts a deck before its analysis is in, so the gain can land on a track the room already hears. It then moves
/// there at <see cref="AutoGainOptions.RampDbPerSec"/> on the frame clock instead of stepping. Everything else (a paused
/// deck, a new load, the DJ switching auto gain) sets it at once. What is published is where the gain is going.</para></remarks>
public sealed class DeckAutoGain : IDeckAutoGain, IFrameTickHandler
{
    private const int FrameOrder = 52;   // the App core acts before the interfaces (100+)

    // The longest frame a ramp counts: after a stalled app thread it carries on instead of catching up in one step.
    private const double MaxFrameSec = 0.1;

    private readonly IDecks _decks;
    private readonly IAutoGainLevel _level;
    private readonly IEventPublisher _publisher;
    private readonly IFrameClock _clock;
    private readonly double _rampDbPerSec;
    // Per deck: the gain sent to TRIM, and the gain it is ramping to (the same when it is not ramping).
    private readonly double[] _gainDb = new double[IDecks.Count];
    private readonly double[] _targetDb = new double[IDecks.Count];
    private DateTime _lastFrame;
    // Last state published per deck, so a repeat (BasicReady also fires for a grid nudge) publishes nothing.
    private readonly DeckAutoGainChanged?[] _published = new DeckAutoGainChanged?[IDecks.Count];

    public DeckAutoGain(IDecks decks, IAutoGainLevel level, IEventPublisher publisher, IFrameClock clock,
        IOptions<AutoGainOptions> options)
    {
        _decks = decks;
        _level = level;
        _publisher = publisher;
        _clock = clock;
        _rampDbPerSec = options.Value.RampDbPerSec;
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
        _lastFrame = _clock.Now;
        _clock.Subscribe(this, FrameOrder);
    }

    public void OnFrame(DateTime now)
    {
        double step = _rampDbPerSec * Math.Clamp((now - _lastFrame).TotalSeconds, 0.0, MaxFrameSec);
        _lastFrame = now;
        for (int deck = 0; deck < IDecks.Count; deck++)
        {
            double left = _targetDb[deck] - _gainDb[deck];
            if (left == 0.0) continue;
            SetGain(deck, Math.Abs(left) <= step ? _targetDb[deck] : _gainDb[deck] + Math.CopySign(step, left));
        }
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
        if (change is DeckChange.BasicReady) ApplyDeck(deck, ramp: _decks.DeckFor(deck).Loading.IsPlaying);
        else if (change is DeckChange.AnalysisReset) ApplyDeck(deck, ramp: false);
    }

    private void ApplyAll()
    {
        for (int deck = 0; deck < IDecks.Count; deck++) ApplyDeck(deck, ramp: false);
    }

    private void ApplyDeck(int deck, bool ramp)
    {
        var session = _decks.DeckFor(deck);
        double? loudness = session.Analysis.Basic?.LoudnessLufs;
        bool applied = On && loudness is not null;
        double gainDb = applied ? _level.GainDbFor(loudness!.Value) : 0.0;
        _targetDb[deck] = gainDb;
        if (!ramp) SetGain(deck, gainDb);

        var state = new DeckAutoGainChanged(deck, applied, gainDb, loudness);
        if (_published[deck] == state) return;
        _published[deck] = state;
        _publisher.Publish(state);
    }

    private void SetGain(int deck, double gainDb)
    {
        _gainDb[deck] = gainDb;
        _decks.DeckFor(deck).Effects.SetParam(DeckEffectIds.Trim, DeckEffectIds.TrimAutoGainParam, gainDb);
    }
}
