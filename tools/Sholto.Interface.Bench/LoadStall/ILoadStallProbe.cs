namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Plays deck 1 in real time while deck 2 loads a long track and switches to stems, and reports whether the audio
/// callback ever stalled and what each load cost the garbage collector.</summary>
public interface ILoadStallProbe
{
    /// <summary>Runs the scenario once over <paramref name="fixture"/>; <paramref name="gcPolicyOff"/> leaves the GC alone.</summary>
    LoadStallReport Run(LoadStallFixture fixture, bool gcPolicyOff);

    /// <summary>Renders deck 1 offline (no real-time thread) for the same number of buffers the scenario spans, with deck 2
    /// loading and switching to stems between buffers when <paramref name="withLoads"/> is true. Deck 2 never plays, so the
    /// output must be identical either way: a difference is a seek, gap or glitch the loads put into the playing deck.</summary>
    float[] RenderPlayingDeck(LoadStallFixture fixture, bool withLoads);

    /// <summary>Renders a deck playing the loaded track offline, switching it to its stems halfway when
    /// <paramref name="switchToStems"/> is true. The stems are balanced to sum back to the track, so the two renders must match to
    /// float rounding: a gap, a seek or a fade at the switch shows up as a difference.</summary>
    float[] RenderLoadedDeck(LoadStallFixture fixture, bool switchToStems);
}
