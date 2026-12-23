using Sholto.App.Library;
using Sholto.App.Transitions;
using Sholto.Data.Cues;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;

namespace Sholto.App.Decks.MemoryCues;

/// <summary>Engages a track's active saved loop when playback reaches it: on each frame, for a deck that is playing
/// with no loop running, a playhead that crossed the active loop's start going forward (and is still before its
/// end) engages it. Never while a phrase transition is queued or running (a loop would break the magnet lock and
/// cancel it). Ticked by the frame clock at order 51. Remembers each deck's playhead from the previous frame; a deck with
/// no track forgets it, so a fresh load never counts as a crossing.</summary>
public sealed class ActiveLoopArming : IFrameTickHandler
{
    // After the cue point (50), before the interfaces (100+).
    private const int ClockOrder = 51;

    private readonly IDecks _decks;
    private readonly IDeckMemory _memory;
    private readonly ISavedLoopBeats _beats;
    private readonly double?[] _previous = new double?[IDecks.Count];
    private readonly Track?[] _track = new Track?[IDecks.Count];
    private readonly ITransitionConductor _transitions;

    public ActiveLoopArming(IDecks decks, IDeckMemory memory, ISavedLoopBeats beats, ITransitionConductor transitions, IFrameClock clock)
    {
        _decks = decks;
        _memory = memory;
        _beats = beats;
        _transitions = transitions;
        clock.Subscribe(this, ClockOrder);
    }

    public void OnFrame(DateTime now)
    {
        for (var deck = 0; deck < IDecks.Count; deck++) Tick(deck, _decks.DeckFor(deck));
    }

    private void Tick(int deck, IDeckSession session)
    {
        if (!session.IsLoaded || !ReferenceEquals(session.LoadedTrack, _track[deck]))
        {
            _track[deck] = session.IsLoaded ? session.LoadedTrack : null;
            _previous[deck] = session.IsLoaded ? session.PlaybackSeconds : null;
            return;
        }
        var playhead = session.PlaybackSeconds;
        var previous = _previous[deck];
        _previous[deck] = playhead;
        if (previous is not { } from || !session.IsPlaying || session.Looping.ActiveLoop is not null || InTransition()) return;
        if (ActiveLoopOf(deck) is not { EndSec: { } end } loop) return;
        if (from < loop.StartSec && loop.StartSec <= playhead && playhead < end)
            session.Looping.EngageLoop(loop.StartSec, end, _beats.WholeBeats(session.SectionGrid, loop.StartSec, end));
    }

    private MemoryPoint? ActiveLoopOf(int deck)
    {
        foreach (var point in _memory.PointsOf(deck))
            if (point.IsActiveLoop && point.IsLoop) return point;
        return null;
    }

    /// <summary>A queued or running phrase transition holds both decks (there are two): a loop now would cancel it.</summary>
    private bool InTransition() =>
        _transitions.Stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running;
}
