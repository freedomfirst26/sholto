using Sholto.Data.Stems;

namespace Sholto.App.Decks;

/// <summary>A deck's stem groups as they are numbered in Commands, Events and the audio layer.</summary>
public static class StemGroups
{
    public const int Drums = 0;
    public const int Vocals = 1;
    public const int Instrumental = 2;

    public const int Count = StemMuteChanged.StemsPerDeck;
}
