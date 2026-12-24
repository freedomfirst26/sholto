using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>The sound of a blend or a cut, from the settings store. The incoming deck is silent through the pre-roll; from
/// the line both decks' gains follow <see cref="ITransitionLanes"/>, with the settings' caps on the incoming deck from the
/// pre-roll and on the outgoing one from the line. At the end every cap is let go (the incoming bass comes back there)
/// and the outgoing deck is paused.
/// <para>The hand wins: an EQ band or stem the DJ touches is released at once and stays released. A channel fader or the
/// crossfader moved after the line releases the gain of the deck it moved, gliding over
/// <see cref="TransitionOptions.ReleaseGlideBeats"/>, and an outgoing deck taken back that way is not paused at the end.</para></summary>
public sealed class BlendCutAutomation : ITransitionAutomation
{
    private const int Lanes = 3;
    private const double Silent = 0.0;
    private const double Open = 1.0;

    private readonly IDecks _decks;
    private readonly IDeckBars _bars;
    private readonly ITransitionSettingsStore _store;
    private readonly ITransitionLanes _lanes;
    private readonly ITransitionTouchWatcher _touches;
    private readonly IDeckAutomation[] _deck;
    private readonly int _blendBars;
    private readonly double _glideBeats;

    // By deck: lanes the DJ took back, the bar the gain was taken back on (null while the automation holds it), and the
    // gain it had then.
    private readonly bool[,] _eqReleased = new bool[IDecks.Count, Lanes];
    private readonly bool[,] _stemReleased = new bool[IDecks.Count, Lanes];
    private readonly double?[] _gainReleasedAt = new double?[IDecks.Count];
    private readonly double[] _gain = new double[IDecks.Count];
    private bool _pastLine;

    public BlendCutAutomation(IDecks decks, IDeckBars bars, ITransitionSettingsStore store, ITransitionLanes lanes,
        ITransitionTouchWatcher touches, IDeckAutomationFactory automations, IOptions<TransitionOptions> options)
    {
        _decks = decks;
        _bars = bars;
        _store = store;
        _lanes = lanes;
        _touches = touches;
        _deck = [automations.Create(0), automations.Create(1)];
        _blendBars = options.Value.LengthBars;
        _glideBeats = options.Value.ReleaseGlideBeats;
    }

    /// <summary>Follows the editor until the line locks the settings.</summary>
    public int LengthBars => _store.Current.Shape == TransitionShape.Blend ? _blendBars : 0;

    public void Begin(TransitionPlan plan)
    {
        Array.Clear(_eqReleased);
        Array.Clear(_stemReleased);
        Array.Clear(_gainReleasedAt);
        _pastLine = false;
        SetGain(plan.ToDeck, Silent);
        _touches.Baseline();
        ApplyCaps(plan.ToDeck, _store.Current.In);
    }

    public bool Advance(TransitionPlan plan, double barsIn)
    {
        var settings = _store.Current;
        bool atLine = barsIn >= 0 && !_pastLine;
        for (int deck = 0; deck < IDecks.Count; deck++)
        {
            var touched = _touches.Poll(deck);
            for (int lane = 0; lane < Lanes; lane++)
            {
                _eqReleased[deck, lane] |= touched.Eq[lane];
                _stemReleased[deck, lane] |= touched.Stems[lane];
            }
            if (_pastLine && touched.Gain) _gainReleasedAt[deck] ??= barsIn;
        }
        if (atLine)
        {
            // Setting the faders up during the pre-roll is not taking them back: only a move from here on is.
            _pastLine = true;
            _touches.Baseline();
        }

        // Every frame, not only on a change: the editor is open until the line, and the DJ may touch a lane at any time.
        ApplyCaps(plan.ToDeck, settings.In);
        if (barsIn < 0) return false;
        ApplyCaps(plan.FromDeck, settings.Out);

        var mix = _lanes.Mix(settings.Shape, LengthBars, barsIn);
        double beatsPerBar = _bars.BeatsPerBar(plan.FromDeck);
        MoveGain(plan.FromDeck, mix.OutGain, barsIn, beatsPerBar);
        MoveGain(plan.ToDeck, mix.InGain, barsIn, beatsPerBar);
        return barsIn >= LengthBars;
    }

    public void Finish(TransitionPlan plan)
    {
        _deck[plan.ToDeck].ReleaseAll();
        var from = _decks.DeckFor(plan.FromDeck);
        // Pause first, while it is still silent: its gain goes back to full only once it no longer plays.
        if (_gainReleasedAt[plan.FromDeck] is null && from.Loading.IsPlaying) from.TogglePlay();
        _deck[plan.FromDeck].ReleaseAll();
    }

    public void Abort(TransitionPlan plan)
    {
        foreach (var deck in _deck) deck.ReleaseAll();
    }

    private void ApplyCaps(int deck, TransitionDeckSettings wanted)
    {
        bool blend = _store.Current.Shape == TransitionShape.Blend;   // a cut leaves both decks' sound alone
        for (int lane = 0; lane < Lanes; lane++)
        {
            if (!blend || _eqReleased[deck, lane]) _deck[deck].ReleaseEq(lane);
            else _deck[deck].SetEqCap(lane, Level(wanted, lane));
            if (!blend || _stemReleased[deck, lane] || Plays(wanted, lane)) _deck[deck].ReleaseStem(lane);
            else _deck[deck].SetStemCap(lane, Silent);
        }
    }

    /// <summary>Follow the lane, or once the DJ took this deck's gain back, glide from where it was to fully open.</summary>
    private void MoveGain(int deck, double lane, double barsIn, double beatsPerBar)
    {
        if (_gainReleasedAt[deck] is not { } releasedAt)
        {
            SetGain(deck, lane);
            return;
        }
        double done = _glideBeats > 0 ? Math.Clamp((barsIn - releasedAt) * beatsPerBar / _glideBeats, 0, 1) : 1;
        _deck[deck].SetGain(_gain[deck] + (Open - _gain[deck]) * done);
    }

    private void SetGain(int deck, double gain)
    {
        _gain[deck] = gain;
        _deck[deck].SetGain(gain);
    }

    private double Level(TransitionDeckSettings s, int band) => band switch { 0 => s.Low, 1 => s.Mid, _ => s.High };

    private bool Plays(TransitionDeckSettings s, int group) => group switch { 0 => s.Drums, 1 => s.Vocals, _ => s.Instrumental };
}
