using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.SetLists;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.SetLists;

/// <inheritdoc cref="ISetListViewModelFactory"/>
public sealed class SetListViewModelFactory(ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber,
    IAppThread appThread, IThemeContext theme, ILogFactory logs, SetPlayViewModel? play = null, SetJoinOnDecks? onDecks = null) : ISetListViewModelFactory
{
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IAppThread _appThread = appThread;
    private readonly IThemeContext _theme = theme;
    private readonly ILogFactory _logs = logs;
    private readonly SetPlayViewModel? _play = play;
    private readonly SetJoinOnDecks? _onDecks = onDecks;

    public SetListViewModel Create(TrackListViewModel trackList)
    {
        var log = _logs.Create("SetListView");
        var geometry = new MinimapGeometry();
        var minimap = new MinimapRenderer(new MinimapPeakDownsampler(), geometry, new MinimapPhraseLines(), new MinimapSectionLabels());
        var overviews = new SongOverviewCache(_asker, new SetSongStripPainter(minimap, geometry), log);
        return new SetListViewModel(_sender, _asker, _subscriber, _appThread, _theme, trackList, new SetPickerViewModel(), overviews,
            new JoinPanelViewModelFactory(_asker, _appThread, _theme, _logs), log, _play, _onDecks);
    }
}
