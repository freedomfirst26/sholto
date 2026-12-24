using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.SetLists;

/// <inheritdoc cref="IJoinPanelViewModelFactory"/>
public sealed class JoinPanelViewModelFactory(IQueryAsker asker, IAppThread appThread, IThemeContext theme, ILogFactory logs) : IJoinPanelViewModelFactory
{
    private readonly IQueryAsker _asker = asker;
    private readonly IAppThread _appThread = appThread;
    private readonly IThemeContext _theme = theme;
    private readonly ILog _log = logs.Create("JoinPanel");

    public JoinPanelViewModel Create(Action<SetJoinDraft> save, Action<JoinPanelViewModel> edit) => new(_asker, _appThread, _theme, _log, save, edit);
}
