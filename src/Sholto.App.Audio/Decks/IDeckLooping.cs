namespace Sholto.App.Audio.Decks;

/// <summary>
/// A deck's beat-synced loop: engage/exit, and halve/double its length. The
/// data provider does the actual sample-accurate wrap; this port only computes
/// where the loop in/out points sit (snapped to the beatgrid) and pushes the
/// region in. See <see cref="DeckLooping"/> for the implementation moved out of
/// <c>Deck</c>.
/// </summary>
public interface IDeckLooping
{
    /// <summary>The deck's current loop, or null if none.</summary>
    LoopRegion? ActiveLoop { get; }

    /// <summary>Fires on the thread that mutated the loop (UI / MIDI). Argument
    /// is the new region or null on exit.</summary>
    event Action<LoopRegion?>? LoopChanged;

    /// <summary>The running loop's length in beats on the beat grid: set when a loop engages, halved and
    /// doubled with it, null with no loop or when its length in beats is not known (a doubling cut short
    /// by the end of the track).</summary>
    double? ActiveLoopBeats { get; }

    /// <summary>Engage an N-bar auto-loop snapped to the nearest downbeat. If a
    /// loop is already active this toggles it off. No-op if the beatgrid hasn't
    /// landed yet, or the deck isn't in stem-mix playback.</summary>
    void EnableBeatLoop(int bars);

    /// <summary>Halve the active loop's length (loop-in stays, loop-out moves).
    /// Ignored when that would be shorter than <see cref="LoopOptions.MinBeats"/>: the loop runs on unchanged.
    /// No-op if not looping.</summary>
    void HalveLoop();

    /// <summary>Double the active loop's length, clamped to track end. No-op if
    /// not looping.</summary>
    void DoubleLoop();

    /// <summary>Exit the active loop; playback continues forward from the
    /// current cursor. No-op if not looping.</summary>
    void ExitLoop();

    /// <summary>Engage a loop from <paramref name="startSec"/> to <paramref name="endSec"/> (track seconds), as a
    /// manual LOOP IN / LOOP OUT or a called saved loop does. Replaces any running loop; never toggles it off. The end
    /// is clamped to the end of the track. Refused (a warning in the log, nothing changes) without stems, with a
    /// negative start, or when the loop would be shorter than the shortest loop the wrap can play.
    /// <see cref="ActiveLoopBeats"/> becomes <paramref name="lengthBeats"/> (null when the length in beats is not
    /// known).</summary>
    void EngageLoop(double startSec, double endSec, double? lengthBeats);

    /// <summary>Move both edges of the running loop to <paramref name="startSec"/> and <paramref name="endSec"/>
    /// (track seconds), as moving a loop edge does. No-op with no loop running; the same refusals as
    /// <see cref="EngageLoop"/>. A wrap held off by a scratch stays held off.</summary>
    void ResizeLoop(double startSec, double endSec, double? lengthBeats);
}
