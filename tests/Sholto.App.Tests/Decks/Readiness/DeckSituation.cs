namespace Sholto.App.Tests.Decks.Readiness;

/// <summary>Everything a deck command can find a deck in: its contents, and what matters besides (is the old track heard, are the stems there).</summary>
public enum DeckSituation
{
    Empty,
    Loading,
    LoadingOverStopped,
    LoadingOverPlaying,
    LoadedNoStems,
    LoadedWithStems,
    Failed,
}
