namespace Sholto.Data.Cues;

/// <summary>How a hot-cue pad triggers its cue. <see cref="Play"/> (the default): one press jumps to the cue and the deck
/// plays on, no holding. <see cref="Hold"/>: the deck plays only while the pad is held and goes back to the cue, stopped,
/// on release.</summary>
public enum HotCueTriggerMode
{
    Play = 0,
    Hold = 1,
}
