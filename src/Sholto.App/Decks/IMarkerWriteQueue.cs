namespace Sholto.App.Decks;

/// <summary>The one line every write to a track's saved positions waits in (memory cues, saved loops, hot cues, the cue
/// point, and the grid follower's remap), so each reaches the store in the order the DJ made it. A cue saved before a
/// grid edit is there to be moved; one saved after it is not moved twice.</summary>
public interface IMarkerWriteQueue
{
    /// <summary>Completes once every write queued so far has finished. Never faults.</summary>
    Task Pending { get; }

    /// <summary>Runs <paramref name="write"/> after every write queued before it. The returned task faults when the
    /// write does; the writes behind it still run.</summary>
    Task Enqueue(Func<Task> write);
}
