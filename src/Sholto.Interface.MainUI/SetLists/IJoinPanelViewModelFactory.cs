using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>Builds the view model of a join that was just opened.</summary>
public interface IJoinPanelViewModelFactory
{
    /// <summary><paramref name="save"/> is called with every edit the DJ has finished.</summary>
    JoinPanelViewModel Create(Action<SetJoinDraft> save, Action<JoinPanelViewModel> edit);
}
