namespace Sholto.App.SetLists;

/// <summary>Where the set list code finds its stores: null until the library database has opened. App thread only.</summary>
public interface ISetListStoreHolder
{
    SetListStores? Current { get; }

    void Attach(SetListStores stores);
}
