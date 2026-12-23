using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>Builds the set list view model. There is one only while Features.SetLists is on.</summary>
public interface ISetListViewModelFactory
{
    SetListViewModel Create(TrackListViewModel trackList);
}
