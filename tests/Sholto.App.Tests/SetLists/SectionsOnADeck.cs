using Sholto.App.Audio.Playback;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Tests.TestDoubles;
using Sholto.App.ExternalTools.StemWorker;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Tests.SetLists;

/// <summary>Loads a track into a real deck behind a real deck session and answers what the session publishes about its bars
/// once the stored analysis and the stored grid have landed. Only the audio (silence), the analysis and the grid store are
/// the test's.</summary>
internal sealed class SectionsOnADeck
{
    private const int Rate = 48000;

    public async Task<DeckSectionsChanged> LoadAsync(string path, BasicAnalysis stored, IGridAdjustmentStore grids)
    {
        using var engine = new MiniAudioEngine();
        var appThread = new SingleThreadAppThread();
        var ports = Deck(new BasicAnalysisAsStored(stored), grids, appThread);
        ports.Playback.AttachEngine(engine, new AudioFormat { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 });

        var bus = new DataBus(new ThrowingFailureSink());
        var sections = new PhraseSectionOptions();
        var session = new DeckSessionFactory(new FixedDeckFactory(ports),
            new PhraseSectionAnalyzer(new BarFeatureExtractor(sections), new PhraseSectionLabeler(sections), sections),
            new SettableFrameClock(), appThread, bus, new RecordingLogFactory(), new NullAudioCallbackStamp()).Create(0);

        var landed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        DeckSectionsChanged last = default;
        bus.Subscribe(new ActionEventHandler<DeckSectionsChanged>(e =>
        {
            last = e;
            if (e.TotalBars > 0) landed.TrySetResult();
        }));

        // A little short of the last column: a real file does not end on a column boundary.
        var frames = stored.Peaks.Min.Length * stored.Peaks.SamplesPerPeak - 100;
        await RunAsync(appThread, () =>
            session.LoadTrack(new Track(path, "Song", "Artist", TimeSpan.FromSeconds(1)), path, new float[frames * 2]));
        await landed.Task.WaitAsync(TimeSpan.FromSeconds(30));
        // The detected grid and the corrected one are published from one turn of the app thread; let that turn finish.
        DeckSectionsChanged corrected = default;
        await RunAsync(appThread, () => corrected = last);
        await RunAsync(appThread, session.Unload);
        return corrected;
    }

    private Task RunAsync(SingleThreadAppThread appThread, Action action)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        appThread.Post(() =>
        {
            try
            {
                action();
                done.SetResult();
            }
            catch (Exception ex)
            {
                done.SetException(ex);
            }
        });
        return done.Task;
    }

    /// <summary>As <see cref="TestDeckFactory"/>, with a stored analysis and a grid store.</summary>
    private IDeckPorts Deck(IAnalysisProvider analyses, IGridAdjustmentStore grids, SingleThreadAppThread appThread)
    {
        var decoder = new AudioFileDecoder([]);
        var reporter = new AnalysisReporter(Array.Empty<string>());
        var vocals = Options.Create(new VocalRegionOptions());
        var logs = new RecordingLogFactory();
        var stems = new StemAnalysisStage(
            new ToolStemAnalysisStep(new NullExternalTool(), _ => Path.GetTempPath(), new FixedStemDevice(StemDevice.Cpu), new ToolOutcomeFactory(), "ffmpeg"),
            new StemDecoderBuilder().Build(decoder),
            new WaveformPeakAnalyzer(new WaveformBandSplitterFactory(new BiquadFactory(), Options.Create(new WaveformBandOptions()))),
            new VocalRegionAnalyzer(vocals, new VocalRegionMeter(vocals), logs.Create("Deck")), reporter,
            new FixedStemDevice(StemDevice.Cpu), new SemaphoreStemGate());
        return new DeckFactory(decoder, stems, reporter, analyses, new NullKeyAnalysisStore(), new NullVocalRegionEditStore(), grids,
            new KeyAnalyzer(Options.Create(new KeyAnalysisOptions())), new BeatgridFactory(), new SoundFlowDeckPlaybackFactory(new DeckEffectFactoryBuilder().Build().Chain,
                new PlaybackProviderFactoryBuilder().Build(), decoder, logs), appThread, Options.Create(new LoopOptions()), Options.Create(new KeyLockOptions()),
            Options.Create(new StemMixtureOptions()), logs).Create();
    }
}
