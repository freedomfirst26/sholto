using Microsoft.Extensions.Options;
using Sholto.App.Lifecycle.Folders;
using Sholto.Data.Folders;
using Sholto.Data.Messaging;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Shell;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Host.Tests.Folders;

/// <summary>The first-run Folders panel wired to the real <see cref="FolderCheck"/>: picking a music folder
/// must light up Continue, or show red text saying why not.</summary>
public class FoldersPanelFirstRunTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("sholto-firstrun-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private sealed class Sink : IHandlerFailureSink
    {
        public void Report(in HandlerFailure failure) => throw new InvalidOperationException(failure.ToString());
    }

    private sealed class Opener : IFolderOpener
    {
        public bool Open(string folder) => true;
    }

    private sealed class CheckHandler(FolderCheck check, string legacy) : IQueryHandler<CheckFolders, Task<FolderCheckResult>>
    {
        public Task<FolderCheckResult> Handle(in CheckFolders query)
        {
            var music = query.Music;
            var analysis = query.Analysis;
            return Task.Run(() =>
            {
                var r = check.Check(music, analysis);
                return r.SuggestedAnalysis is null && !string.IsNullOrWhiteSpace(music) ? r with { SuggestedAnalysis = legacy } : r;
            });
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Picking_a_music_folder_on_first_run_lights_up_Continue(bool trailingSlash)
    {
        var music = Directory.CreateDirectory(Path.Combine(_root, "Music")).FullName;
        if (trailingSlash) music += "/";
        var bus = new DataBus(new Sink());
        bus.Register(new CheckHandler(new FolderCheck(Options.Create(new AnalysisFolderOptions())), Path.Combine(_root, "legacy")));
        var vm = new FoldersViewModel(bus, bus, bus, new FolderRowViewModelFactory(),
            new RecordingFolderViewModel(bus, bus, new Opener()), Options.Create(new FoldersPanelOptions()),
            new Sholto.TestSupport.Logging.RecordingLogFactory());
        vm.Show(new FoldersNeeded(FoldersReason.FirstRun,
            new FolderRow(null, FolderRowState.NotChosen, null), new FolderRow(null, FolderRowState.NotChosen, null), 0));

        vm.Pick(vm.Music, music);
        for (int i = 0; i < 200 && !vm.CanConfirm; i++) await Task.Delay(25);

        Assert.True(vm.CanConfirm, $"music problem: {vm.Music.Problem}; analysis: {vm.Analysis.Path} / {vm.Analysis.Problem}");
    }
}
