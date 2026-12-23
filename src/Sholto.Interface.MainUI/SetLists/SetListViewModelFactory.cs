using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.SetLists;

/// <inheritdoc cref="ISetListViewModelFactory"/>
public sealed class SetListViewModelFactory(ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber,
    IAppThread appThread, IThemeContext theme, ILogFactory logs) : ISetListViewModelFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IAppThread _appThread = appThread;
    private readonly IThemeContext _theme = theme;
    private readonly ILogFactory _logs = logs;

    public SetListViewModel Create(TrackListViewModel trackList) =>
        new(_sender, _asker, _subscriber, _appThread, _theme, trackList, new SetPickerViewModel(),
            new JoinPanelViewModelFactory(_asker, _appThread, _theme, _logs), _logs.Create("SetListView"));
}
