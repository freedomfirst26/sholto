using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.SetLists;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>A song overview cache over the real painter, with a full waveform for every song. What it hands back to the
/// UI thread runs when the test says so.</summary>
internal sealed class OverviewRig : IQueryHandler<GetSongOverview, Task<SongOverview?>>, ISetSongStripPainter
{
    private readonly System.Collections.Concurrent.BlockingCollection<Action> _posted = [];
    private readonly SetSongStripPainter _painter;
    private int _painted;

    public OverviewRig()
    {
        AvaloniaTestApp.EnsureStarted();
        var bus = new DataBus(new ThrowingFailureSink());
        bus.Register<GetSongOverview, Task<SongOverview?>>(this);
        var geometry = new MinimapGeometry();
        _painter = new SetSongStripPainter(
            new MinimapRenderer(new MinimapPeakDownsampler(), geometry, new MinimapPhraseLines(), new MinimapSectionLabels()), geometry);
        Cache = new SongOverviewCache(bus, this, new RecordingLogFactory().Create("Overview")) { Post = _posted.Add };
        Cache.PictureReady += Ready.Add;
        Theme = new ThemeStackFactory(new RecordingLogFactory()).Build().Context.Current;
        Style = new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create().ById("three-band");
    }

    public SongOverviewCache Cache { get; }
    public SholtoTheme Theme { get; }
    public IWaveformStyleStrategy Style { get; }
    public List<Guid> Ready { get; } = [];
    public int Asked { get; private set; }
    public int Painted => _painted;

    public SetSongStripLook Look(SongProfile song, int width = 742) =>
        new(song, Theme.Minimap, Theme.Waveform, Style, width, 33, 1);

    /// <summary>Runs the next piece of work handed to the UI thread: an answer, or a finished picture.</summary>
    public void RunNext()
    {
        Assert.True(_posted.TryTake(out var work, TimeSpan.FromSeconds(20)), "nothing was handed back");
        work();
    }

    public Task<SongOverview?> Handle(in GetSongOverview query)
    {
        Asked++;
        float[] Full(float level) => [.. Enumerable.Repeat(level, 2048)];
        return Task.FromResult<SongOverview?>(new SongOverview(Full(1), Full(0.6f), Full(0.2f)));
    }

    public SKImage? Paint(SetSongStripLook look, SongOverview? overview)
    {
        Interlocked.Increment(ref _painted);
        return _painter.Paint(look, overview);
    }
}
