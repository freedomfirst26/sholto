using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>See <see cref="ITransitionStems"/>. A stem that should be off is switched off with the deck's own stem switch, so
/// the pads and the screen show it and one press brings it back. A stem on its way (<see cref="TransitionStemMove.Ride"/>)
/// has a cap on top of the DJ's level; every ending lets all caps go, so none is ever left behind.
/// <para>The hand wins: from <see cref="Begin"/> on a stem whose switch or level the DJ moves is let go at once and stays the
/// DJ's. A stem that was already off is not switched on: only what the transition took away comes back.</para>
/// <para>A deck without its stems is left alone; stems that land half-way join in from there.</para></summary>
public sealed class TransitionStems(IDecks decks, ITransitionSettingsStore settings, IStemTouchWatcher touches,
    IOptions<TransitionOptions> options) : ITransitionStems
{
    private const double Silent = 0.0;
    private const double Open = 1.0;

    private readonly IDecks _decks = decks;
    private readonly ITransitionSettingsStore _settings = settings;
    private readonly IStemTouchWatcher _touches = touches;
    private readonly double _stayLevel = options.Value.StemStayLevel;

    // By deck and stem group: the DJ took it back; the transition switched it off; the cap it has now.
    private readonly bool[,] _djs = new bool[IDecks.Count, StemGroups.Count];
    private readonly bool[,] _switchedOff = new bool[IDecks.Count, StemGroups.Count];
    private readonly double[,] _cap = new double[IDecks.Count, StemGroups.Count];

    public void Begin(TransitionPlan plan)
    {
        Array.Clear(_djs);
        Array.Clear(_switchedOff);
        for (int deck = 0; deck < IDecks.Count; deck++)
            for (int group = 0; group < StemGroups.Count; group++)
            {
                _cap[deck, group] = Open;
                _touches.Accept(deck, group);
            }
        Advance(plan, double.NegativeInfinity, lengthBars: 0);
    }

    public void Advance(TransitionPlan plan, double barsIn, int lengthBars)
    {
        // Every frame, not only on a change: the editor is open until the line, and the DJ may touch a stem at any time.
        double done = barsIn <= 0 ? 0 : lengthBars > 0 ? Math.Min(1, barsIn / lengthBars) : 1;
        bool ride = _settings.Current.StemMove == TransitionStemMove.Ride;
        for (int group = 0; group < StemGroups.Count; group++)
        {
            NoticeTouch(plan.FromDeck, group);
            NoticeTouch(plan.ToDeck, group);
            Move(plan.ToDeck, group, stays: Plays(_settings.Current.In, group), ride, level: done);
            if (barsIn >= 0) Move(plan.FromDeck, group, stays: Plays(_settings.Current.Out, group), ride, level: 1 - done);
        }
    }

    public void Arrive(TransitionPlan plan)
    {
        for (int group = 0; group < StemGroups.Count; group++)
        {
            Restore(plan.ToDeck, group);
            Settle(plan.FromDeck, group, off: _cap[plan.FromDeck, group] < Open);
        }
    }

    public void GiveBack(TransitionPlan plan)
    {
        for (int group = 0; group < StemGroups.Count; group++)
        {
            Restore(plan.FromDeck, group);
            Restore(plan.ToDeck, group);
        }
    }

    public void LeaveAsHeard(TransitionPlan plan)
    {
        for (int group = 0; group < StemGroups.Count; group++)
        {
            Settle(plan.FromDeck, group, off: _cap[plan.FromDeck, group] < _stayLevel);
            Settle(plan.ToDeck, group, off: _cap[plan.ToDeck, group] < _stayLevel);
        }
    }

    private void Move(int deck, int group, bool stays, bool ride, double level)
    {
        if (_djs[deck, group]) return;
        if (stays)
        {
            Restore(deck, group);
        }
        else if (ride)
        {
            if (!_decks.DeckFor(deck).HasStems) return;
            // The cap first: a stem that comes back on is already at its level.
            SetCap(deck, group, level);
            SwitchOn(deck, group);
        }
        else
        {
            SwitchOff(deck, group);
            SetCap(deck, group, Open);
        }
    }

    /// <summary>The DJ moved this stem's switch or level: all of it is the DJ's until the next transition.</summary>
    private void NoticeTouch(int deck, int group)
    {
        if (_djs[deck, group] || !_touches.Moved(deck, group)) return;
        _djs[deck, group] = true;
        _switchedOff[deck, group] = false;
        SetCap(deck, group, Open);
    }

    private void Restore(int deck, int group)
    {
        SetCap(deck, group, Open);
        SwitchOn(deck, group);
    }

    /// <summary>End with no cap: off on the deck's own switch, or on.</summary>
    private void Settle(int deck, int group, bool off)
    {
        if (off && !_djs[deck, group]) SwitchOff(deck, group);
        SetCap(deck, group, Open);
    }

    private void SwitchOff(int deck, int group)
    {
        var session = _decks.DeckFor(deck);
        if (_switchedOff[deck, group] || !session.HasStems || !session.IsStemActive(group)) return;
        _switchedOff[deck, group] = true;
        Switch(deck, group, on: false);
    }

    private void SwitchOn(int deck, int group)
    {
        if (!_switchedOff[deck, group]) return;
        _switchedOff[deck, group] = false;
        Switch(deck, group, on: true);
    }

    private void Switch(int deck, int group, bool on)
    {
        _decks.DeckFor(deck).SwitchStem(group, on);
        _touches.Accept(deck, group);
    }

    private void SetCap(int deck, int group, double cap)
    {
        if (_cap[deck, group] == cap) return;
        _cap[deck, group] = cap;
        _decks.DeckFor(deck).Stems.SetStemGroupCap(group, Math.Clamp(cap, Silent, Open));
    }

    private bool Plays(TransitionDeckSettings s, int group) => group switch
    {
        StemGroups.Drums => s.Drums,
        StemGroups.Vocals => s.Vocals,
        _ => s.Instrumental,
    };
}
