namespace Sholto.Interface.MainUI.SetLists;

/// <summary>How far the playing set is with one song.</summary>
/// <param name="Deck">The deck it is on or goes to, from 0; no meaning for the other songs.</param>
/// <param name="IsWaiting">The next song is not ready on its deck yet.</param>
public readonly record struct SetSongPlay(SetSongPart Part, int Deck = -1, bool IsWaiting = false, string Tip = "");
