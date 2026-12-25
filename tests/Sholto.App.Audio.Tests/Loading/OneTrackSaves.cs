using Sholto.App.Decks;

namespace Sholto.App.Audio.Tests.Loading;

/// <summary>Every deck holds one and the same saved track; reads answer at once and writes are dropped.</summary>
internal sealed class OneTrackSaves : IDeckTrackSaves
{
    private readonly Guid _id = new("11111111-1111-1111-1111-111111111111");

    public Guid TrackIdOf(int deck) => _id;

    public void Persist(string op, Func<Task> write) { }

    public async Task LoadAsync<T>(int deck, Func<Guid, Task<T>> read, Action<T> apply) => apply(await read(_id));
}
