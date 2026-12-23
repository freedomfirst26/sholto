namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListStoreHolder"/>
public sealed class SetListStoreHolder : ISetListStoreHolder
{
    public SetListStores? Current { get; private set; }

    public void Attach(SetListStores stores) => Current = stores;
}
