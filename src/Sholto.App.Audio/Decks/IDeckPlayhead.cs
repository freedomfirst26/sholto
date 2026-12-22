namespace Sholto.App.Audio.Decks;

/// <summary>Read-only view of where the deck's playhead is.</summary>
public interface IDeckPlayhead
{
    long PositionFrames { get; }
    double PlayPosition { get; }

    /// <summary>Length of the loaded track in seconds; 0 when nothing is loaded.</summary>
    double TrackSeconds { get; }
}
