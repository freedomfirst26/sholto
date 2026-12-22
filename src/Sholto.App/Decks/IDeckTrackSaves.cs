namespace Sholto.App.Decks;

public interface IDeckTrackSaves
{
    Guid TrackIdOf(int deck);

    void Persist(string op, Func<Task> write);

    Task LoadAsync<T>(int deck, Func<Guid, Task<T>> read, Action<T> apply);
}
