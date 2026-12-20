namespace Sholto.App.Library.Rekordbox;

/// <summary>A cue colour as rekordbox writes it (the Red, Green, Blue attributes of a <c>POSITION_MARK</c>).</summary>
public readonly record struct RekordboxRgb(byte R, byte G, byte B);
