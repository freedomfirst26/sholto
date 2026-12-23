using Microsoft.Extensions.Options;
using Sholto.Data.Decks;

namespace Sholto.Interface.Controller.PlayLights;

/// <summary>See <see cref="IPlayLightChase"/>. A deck chases while <see cref="IPlayLightHandover"/> says so and it
/// has a beatgrid; the beat comes from its playhead on that grid, so tempo changes and seeks need nothing extra.
/// Only a changed light is written.</summary>
public sealed class PlayLightChase(IControlSurface surface, IPlayLightPattern pattern, IPlayLightHandover handover,
    IOptions<PlayLightChaseOptions> options) : IPlayLightChase
{
    private const int Decks = 2;

    private readonly IControlSurface _surface = surface;
    private readonly IPlayLightPattern _pattern = pattern;
    private readonly IPlayLightHandover _handover = handover;
    private readonly bool _enabled = options.Value.Enabled;
    private readonly bool _syncStaysLit = options.Value.SyncStaysLit;
    private readonly DeckChaseState[] _decks = [new(), new()];

    public void SetBeatSyncLight(int deck, bool on)
    {
        _decks[deck].BaseSync = on;
        Paint(deck, forceSync: true, forceLoop: false);
    }

    public void SetLoopLights(int deck, bool inOn, bool outOn)
    {
        _decks[deck].BaseIn = inOn;
        _decks[deck].BaseOut = outOn;
        Paint(deck, forceSync: false, forceLoop: true);
    }

    public void SetPlaying(int deck, bool playing, bool ending)
    {
        _decks[deck].Ending = ending;
        _handover.SetPlaying(deck, playing);
        PaintAll();
    }

    public void SetMix(in DeckMixChanged mix)
    {
        if ((uint)mix.Deck >= Decks) return;
        _handover.SetGain(mix.Deck, mix.GainKnown, mix.EffectiveGain);
        PaintAll();
    }

    public void SetLoopActive(int deck, bool active) => _decks[deck].LoopActive = active;

    public void SetLoopEditing(int deck, bool editing) => _decks[deck].LoopEditing = editing;

    public void SetSections(in DeckSectionsChanged sections)
    {
        if ((uint)sections.Deck >= Decks) return;
        var state = _decks[sections.Deck];
        state.Sections = sections.Sections;
        state.FirstDownbeatSec = sections.FirstDownbeatSec;
        state.BarPeriodSec = sections.BarPeriodSec;
        state.BeatsPerBar = sections.BeatsPerBar;
        Paint(sections.Deck, forceSync: false, forceLoop: false);
    }

    public void SetPosition(int deck, double seconds)
    {
        if ((uint)deck >= Decks) return;
        _decks[deck].Seconds = seconds;
        Paint(deck, forceSync: false, forceLoop: false);
    }

    private void PaintAll()
    {
        for (var deck = 0; deck < Decks; deck++) Paint(deck, forceSync: false, forceLoop: false);
    }

    private void Paint(int deck, bool forceSync, bool forceLoop)
    {
        var state = _decks[deck];
        var sync = state.BaseSync;
        var inLit = state.BaseIn;
        var outLit = state.BaseOut;
        if (_enabled && _handover.Runs(deck) && state.BarPeriodSec > 0 && state.BeatsPerBar > 0)
        {
            var beat = (state.Seconds - state.FirstDownbeatSec) / (state.BarPeriodSec / state.BeatsPerBar);
            var chase = _pattern.At(beat, state.BeatsPerBar, NextBoundaryBar(state, beat / state.BeatsPerBar));
            // The end-of-track flash wins over the chase and the countdown.
            if (!state.Ending) sync = !chase.Countdown && _syncStaysLit && state.BaseSync ? !chase.Sync : chase.Sync;
            if (!state.LoopActive && !state.LoopEditing)
            {
                inLit = chase.In;
                outLit = chase.Out;
            }
        }
        if (forceSync || sync != state.ShownSync)
        {
            state.ShownSync = sync;
            _surface.SetBeatSyncLight(deck, sync);
        }
        if (forceLoop || inLit != state.ShownIn || outLit != state.ShownOut)
        {
            state.ShownIn = inLit;
            state.ShownOut = outLit;
            _surface.SetLoopLights(deck, inLit, outLit);
        }
    }

    /// <summary>The first section start after <paramref name="bar"/>, or -1. The track's own start is not one.</summary>
    private int NextBoundaryBar(DeckChaseState state, double bar)
    {
        var next = -1;
        for (var i = 0; i < state.Sections.Count; i++)
        {
            var start = state.Sections[i].StartBar;
            if (start > 0 && start > bar && (next < 0 || start < next)) next = start;
        }
        return next;
    }
}
