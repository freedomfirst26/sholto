using Sholto.App.Audio.Decks;


namespace Sholto.TestSupport.Decks;

/// <summary>A playhead the test moves. <see cref="OnRead"/>, when set, runs before each read of
/// <see cref="PositionFrames"/> (a test plays the audio thread there, e.g. a callback landing mid-frame).</summary>
internal sealed class ScriptedPlayhead : IDeckPlayhead
{
    private long _positionFrames;

    public Action? OnRead { get; set; }

    public long PositionFrames
    {
        get
        {
            OnRead?.Invoke();
            return _positionFrames;
        }
        set => _positionFrames = value;
    }

    public double PlayPosition { get; set; }

    public double TrackSeconds { get; set; }
}
