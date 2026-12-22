namespace Sholto.App.Decks;

public interface IDeckTrackDataReload
{
    Task ReloadAsync(int deck, Func<bool> sameTrackLoaded);
}
