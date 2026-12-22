using Sholto.Data.Mixer;

namespace Sholto.App.Library.Rekordbox;

/// <summary>Maps a rekordbox cue colour onto Sholto's eight cue colours.</summary>
public interface IRekordboxCueColours
{
    /// <summary>The cue colour nearest in hue, or null for a grey, washed-out or very dark colour (the caller then
    /// uses its default colour).</summary>
    CueColour? Nearest(RekordboxRgb rgb);
}
