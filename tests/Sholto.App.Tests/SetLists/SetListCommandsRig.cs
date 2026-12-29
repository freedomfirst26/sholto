using System.Threading.Channels;
using Microsoft.Extensions.Options;
using Sholto.App.SetLists;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

/// <summary>The write commands over an in-memory store and a real app thread, with every published event in order.</summary>
internal sealed class SetListCommandsRig : IEventPublisher
{
    private readonly SingleThreadAppThread _appThread = new();
    private readonly Channel<IEvent> _events = Channel.CreateUnbounded<IEvent>();

    public SetListCommandsRig(int badBar = -1)
    {
        Reader = new StoredSetReader(Store);
        var stores = new SetListStoreHolder();
        stores.Attach(new SetListStores(Store, null!, null!, null!, null!));   // the writes use the sets alone
        Commands = new SetListCommands(stores, new SetListEditor(new FixedJoinCheck(badBar), Options.Create(new SetListOptions())),
            new ReadySongProfileReader(_appThread), Reader, _appThread, this, TimeProvider.System, Log);
    }

    public InMemorySetListStore Store { get; } = new();
    public StoredSetReader Reader { get; }
    public RecordingLog Log { get; } = new("SetLists");
    public Origin Origin { get; } = new("test", "test", "test");
    private SetListCommands Commands { get; }

    public void Publish<T>(in T e) where T : struct, IEvent
    {
        Assert.True(_appThread.IsCurrent, "published off the app thread");
        _events.Writer.TryWrite(e);
    }

    /// <summary>Sends the commands back to back on the app thread.</summary>
    public void Send(params Action<ISetListCommands>[] sends) => _appThread.Post(() =>
    {
        foreach (var send in sends) send(Commands);
    });

    public async Task<T> NextAsync<T>() where T : struct, IEvent =>
        Assert.IsType<T>(await _events.Reader.ReadAsync(TestContext.Current.CancellationToken).AsTask()
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));

    /// <summary>Creates a set of these songs and swallows both of its events.</summary>
    public async Task<SetListDetail> CreateAsync(string name, params Guid[] trackIds)
    {
        Send(commands => commands.Handle(new SaveSetList(Guid.NewGuid(), Guid.Empty, 0, name,
            trackIds.Select(id => new SetSongDraft(id, Guid.Empty)).ToArray(), Origin)));
        var answer = await NextAsync<SetListWriteFinished>();
        Assert.Equal(new SetListsChanged(answer.Detail!.Id, 1, false), await NextAsync<SetListsChanged>());
        return answer.Detail;
    }
}
