using Microsoft.Extensions.Options;
using Sholto.Data.Appearance;
using Sholto.Data.Decks;
using Sholto.App.Decks;
using Sholto.App.Decks.Loops;

namespace Sholto.App.Performance;

/// <summary>Routes platter commands: loop-lock check, then scratch or silent seek, then mark the deck as
/// jogged — all in one place. Runs at ~100 Hz on the app thread: no allocation, no LINQ, no closures.</summary>
public sealed class Platter : IPlatter
{
    private readonly IDecks _decks;
    private readonly IScratchEngine _scratch;
    private readonly IJogSeek _seek;
    private readonly IJogRecencyWriter _recency;
    private readonly ScratchOptions _options;
    private readonly IManualLoopControl _manualLoop;

    public Platter(IDecks decks, IScratchEngine scratch, IJogSeek seek, IJogRecencyWriter recency,
                   IOptions<ScratchOptions> options, IManualLoopControl manualLoop)
    {
        _manualLoop = manualLoop;
        _decks = decks;
        _scratch = scratch;
        _seek = seek;
        _recency = recency;
        _options = options.Value;
    }

    /// <summary>The platter's touch sensor, both edges. <see cref="TouchPlatter.Shifted"/> is the
    /// interface's Shift state: Shift + touch is the silent fast-search, not a grab. While the deck is in loop
    /// IN / OUT ADJUST a touch does not scratch; a release still reaches the scratch engine, so a grab made before
    /// the mode began is never left held.</summary>
    public void Handle(in TouchPlatter command)
    {
        if (command.Touching && _manualLoop.IsAdjusting(command.Deck)) return;
        _scratch.Touch(command.Deck, command.Touching, command.Shifted);
    }

    /// <summary>The platter turned. Shift + top platter is the silent fast seek through the track,
    /// bypassing the audible scratch.</summary>
    public void Handle(in TurnPlatter command)
    {
        var deck = command.Deck;
        // IN / OUT ADJUST: the jog moves the loop edge, and nothing else hears the tick.
        if (_manualLoop.TryAdjust(deck, command.Delta)) return;
        // Loop active: the silent seek paths (Shift-seek, side-ring nudge) still move the deck, so a running loop can
        // be lined up with the other deck; the jog seek folds its target into the loop (JogSeek), so the playhead never
        // leaves it. (They used to be ignored in a loop: bug 2026-12-20.) An audible scratch or backspin overrides the
        // wrap while touched or following (DeckScratch suspends it) and normal play resumes on release.
        var session = _decks.DeckFor(deck);

        if (command.Shifted)
        {
            _seek.Add(deck, command.Delta * _options.TopPlatterSecsPerTick * _options.ShiftSeekMultiplier);
            _recency.MarkJogged(deck);
            return;
        }

        // Top platter on a scratch-capable deck: route into the scratch
        // velocity accumulator instead of the silent-seek pipeline —
        // the tick turns this into an audible varispeed rate rather than a
        // Seek. Side ring always keeps the old nudge behaviour, and the
        // top platter falls back to it too on a deck that can't scratch
        // yet (still on the streaming/pre-decode provider).
        // A released platter that is still free-spinning keeps ticking on the edge CC: while the engine is
        // following it, those ticks drive the audio too (playback is suspended) instead of nudging the seek.
        bool followingRelease = command.Surface == PlatterSurface.SideRing && _scratch.StateOf(deck).Following;
        if ((command.Surface == PlatterSurface.Top || followingRelease) && session.Scratch.CanScratch)
        {
            _scratch.Turn(deck, command.Delta);
        }
        else
        {
            // Accumulate; the frame flushes it into one Seek per deck — each Seek
            // flushes SoundFlow's buffer, so per-event seeks (~100/s) would glitch.
            double secsPerTick = command.Surface == PlatterSurface.Top ? _options.TopPlatterSecsPerTick : _options.SideRingSecsPerTick;
            _seek.Add(deck, command.Delta * secsPerTick);
        }
        _recency.MarkJogged(deck);
    }
}
