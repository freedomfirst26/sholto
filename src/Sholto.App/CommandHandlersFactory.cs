using Microsoft.Extensions.Options;
using Sholto.Data.Analysis;
using Sholto.Data.Appearance;
using Sholto.Data.BeatFx;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Folders;
using Sholto.Data.Library;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Output;
using Sholto.Data.PadEffects;
using Sholto.Data.Recording;
using Sholto.Data.SetLists;
using Sholto.Data.Stems;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Tracklist;
using Sholto.Data.Transitions;
using Sholto.Data.Tutorial;
using Sholto.Data.VocalClash;
using Sholto.App.Commands;
using Sholto.App.Mixer;
using Sholto.App.Audio.BeatFx;
using Sholto.App.BeatFx;
using Sholto.App.Decks;
using Sholto.App.Decks.Loops;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Glance;
using Sholto.App.Lifecycle;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.App.Performance;
using Sholto.App.SetLists;
using Sholto.App.Transitions;

namespace Sholto.App;

/// <summary>Builds every command and query handler and registers them on the bus.</summary>
public sealed class CommandHandlersFactory(IAppThread appThread, IEventPublisher publisher, IHintCounter hintCounter, IOptions<GlanceOptions> glanceOptions,
    ILogFactory logs, IOptions<BeatJumpOptions> beatJumpOptions, ICommandHandler<ToggleMixRecording> mixRecording,
    IBeatFxCatalog beatFxCatalog, IOptions<BeatFxOptions> beatFxOptions) : ICommandHandlersFactory
{
    private readonly IOptions<BeatJumpOptions> _beatJumpOptions = beatJumpOptions;
    private readonly ICommandHandler<ToggleMixRecording> _mixRecording = mixRecording;
    private readonly IBeatFxCatalog _beatFxCatalog = beatFxCatalog;
    private readonly IOptions<BeatFxOptions> _beatFxOptions = beatFxOptions;
    private readonly IHintCounter _hintCounter = hintCounter;
    private readonly IOptions<GlanceOptions> _glanceOptions = glanceOptions;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ILogFactory _logs = logs;

    public void Register(ICommandRegistry registry, IQueryRegistry queries, CoreStack core, ICueRouting cueRouting,
        IInspectMode inspectMode, IPlatter platter, IAppLifecycle lifecycle, ITransitionConductor? transition,
        ISetPlayer? setPlayer)
    {
        var transport = new TransportCommandHandlers(core.Decks, core.Playback, cueRouting, core.CuePoint);
        registry.Register<TogglePlay>(transport);
        registry.Register<PressCue>(transport);
        registry.Register<RestartTrack>(transport);
        registry.Register<SeekDeck>(transport);
        registry.Register<ToggleHeadphoneCue>(transport);
        registry.Register<ToggleMasterCue>(transport);
        registry.Register<SetHeadphoneMix>(transport);
        registry.Register<CycleTempoRange>(transport);

        // Record the master output to a WAV file, and stop.
        registry.Register<ToggleMixRecording>(_mixRecording);

        var mixer = new MixerCommandHandlers(core.Decks, core.Mixer);
        registry.Register<SetCrossfader>(mixer);
        registry.Register<SetChannelVolume>(mixer);
        registry.Register<SetEq>(mixer);
        registry.Register<SetTrim>(mixer);
        registry.Register<SetStemLevel>(mixer);
        registry.Register<SetFilter>(mixer);
        registry.Register<SetTempo>(mixer);

        // The BEAT arrows steer whatever was touched last: the pad beat effects or the Beat FX unit.
        var beatArrowFocus = new BeatArrowFocus();
        var beatFx = new BeatFxLengths(core.Decks, _publisher, beatArrowFocus);
        var beatFxUnit = new BeatFxUnit(core.Decks, _publisher, _beatFxCatalog, _beatFxOptions, beatArrowFocus);
        var beatFxHandlers = new BeatFxCommandHandlers(beatFx, beatFxUnit, beatArrowFocus);
        registry.Register<ChangeBeatFxLength>(beatFxHandlers);
        registry.Register<ToggleBeatFx>(beatFxHandlers);
        registry.Register<StepBeatFxSelect>(beatFxHandlers);
        registry.Register<SetBeatFxLevel>(beatFxHandlers);
        registry.Register<NudgeBeatFxLevel>(beatFxHandlers);
        registry.Register<SetBeatFxChannel>(beatFxHandlers);
        registry.Register<CycleBeatFxChannel>(beatFxHandlers);
        // The strip and the FX ON/OFF LED start from the defaults before anything is touched.
        beatFxUnit.Announce();

        var pads = new PadCommandHandlers(core.Decks, cueRouting, core.HotCues, new BeatJumpSize(_beatJumpOptions), beatFx);
        registry.Register<ToggleStem>(pads);
        registry.Register<HoldEcho>(pads);
        registry.Register<HoldRoll>(pads);
        registry.Register<HoldCrush>(pads);
        registry.Register<HoldTrans>(pads);
        registry.Register<HoldPadEffect>(pads);
        registry.Register<SelectPadPage>(pads);
        registry.Register<PressHotCue>(pads);
        registry.Register<DeleteHotCue>(pads);
        registry.Register<UpdateHotCue>(pads);
        registry.Register<SetHotCueMode>(pads);
        registry.Register<SetHotCueAtPlayhead>(pads);
        registry.Register<BeatJump>(pads);
        registry.Register<HalveBeatJump>(pads);
        registry.Register<DoubleBeatJump>(pads);
        registry.Register<SoloStem>(pads);

        var loops = new LoopCommandHandlers(core.Decks);
        registry.Register<ToggleBeatLoop>(loops);
        registry.Register<HalveLoop>(loops);
        registry.Register<DoubleLoop>(loops);
        registry.Register<NudgeGrid>(loops);
        registry.Register<OpenGridEditor>(loops);

        // Manual LOOP IN / LOOP OUT, RELOOP, the IN / OUT ADJUST toggle and a dragged loop edge.
        var manualLoop = new ManualLoopCommandHandlers(core.ManualLoop);
        registry.Register<PressLoopIn>(manualLoop);
        registry.Register<PressLoopOut>(manualLoop);
        registry.Register<Reloop>(manualLoop);
        registry.Register<ToggleLoopAdjust>(manualLoop);
        registry.Register<MoveLoopEdge>(manualLoop);

        // MEMORY, CUE/LOOP CALL (halve / double a running loop, else call a memory point), DELETE, and the screen's
        // call, edit and delete of one memory cue or saved loop.
        var memory = new MemoryCommandHandlers(core.Decks, core.Memory);
        registry.Register<AddMarker>(memory);
        registry.Register<PressCueLoopCall>(memory);
        registry.Register<DeleteCalledMemory>(memory);
        registry.Register<CallMemoryPoint>(memory);
        registry.Register<UpdateMemoryPoint>(memory);
        registry.Register<DeleteMemoryPoint>(memory);

        registry.Register<SetSearchPick>(core.SearchPick);
        registry.Register<LoadSelectedIntoDeck>(core.Loader);
        registry.Register<LoadTrackIntoDeck>(core.Loader);
        registry.Register<UndoLastLoad>(core.Loader);

        // The library commands and queries (selection, browse knob, tags, crates) and the on-screen deck tuning.
        var membership = core.CrateMembership;
        var library = new LibraryCommandHandlers(core.Library, _appThread, _publisher, membership,
            _logs.Create("Tags"), _logs.Create("Crate"));
        registry.Register<SelectTrack>(library);
        registry.Register<RotateBrowse>(library);
        registry.Register<SetTrackRating>(library);
        registry.Register<AddTagToTrack>(library);
        registry.Register<RemoveTagFromTrack>(library);
        registry.Register<AddTrackToCrate>(library);
        registry.Register<CreateCrate>(library);
        registry.Register<CreateTag>(library);
        registry.Register<SaveTrackListAsCrate>(new SaveTrackListAsCrateHandler(core.Library, core.TrackList, _appThread, _publisher,
            membership, _logs.Create("Crate")));
        var libraryQueries = new LibraryQueryHandlers(core.Library);
        queries.Register<GetTrackTags, Task<IReadOnlyList<string>>>(libraryQueries);
        queries.Register<SuggestTags, Task<IReadOnlyList<string>>>(libraryQueries);
        queries.Register<SearchTags, Task<IReadOnlyList<TagHit>>>(libraryQueries);
        queries.Register<TopTags, Task<IReadOnlyList<TagHit>>>(libraryQueries);
        queries.Register<TagsByName, Task<IReadOnlyList<TagHit>>>(libraryQueries);
        queries.Register<SearchGenres, Task<IReadOnlyList<GenreHit>>>(libraryQueries);
        queries.Register<SearchCrates, Task<IReadOnlyList<CrateRef>>>(libraryQueries);

        // Glance: rank the whole catalogue, narrowed by the chips, against the other deck, suggest the load target.
        queries.Register<RankTracks, Task<RankedTracks>>(
            new RankTracksHandler(core.Library, core.Decks, new GlanceRanker(new FitScorer(_glanceOptions), new GlanceQueryFactory(), new GlanceMatcher()),
                new GlanceScope(), membership, core.TrackList, _glanceOptions));
        queries.Register<SuggestLoadTarget, int>(new SuggestLoadTargetHandler(core.Decks));
        registry.Register<LoadSongToTrackList>(core.TrackList);
        registry.Register<LoadSongsToTrackList>(core.TrackList);
        registry.Register<LoadCrateToTrackList>(core.TrackList);
        registry.Register<LoadTagToTrackList>(core.TrackList);
        registry.Register<LoadGenreToTrackList>(core.TrackList);
        registry.Register<RemoveFromTrackList>(core.TrackList);
        registry.Register<RemoveSourceFromTrackList>(core.TrackList);
        registry.Register<MoveInTrackList>(core.TrackList);
        registry.Register<SortTrackList>(core.TrackList);
        registry.Register<ClearTrackList>(core.TrackList);

        var tuning = new DeckTuningCommandHandlers(core.Decks);
        registry.Register<ChangeBpmMultiplier>(tuning);
        registry.Register<ResetDeckToAnalysis>(tuning);
        registry.Register<AdjustBpm>(tuning);
        registry.Register<NudgeGridFine>(tuning);
        registry.Register<ToggleTuneEditor>(tuning);
        registry.Register<CloseTuneEditor>(tuning);
        registry.Register<ClickGrid>(tuning);
        // Key lock flipped per deck; the lifecycle remembers it.
        registry.Register<ToggleKeyLock>(tuning);
        registry.Register<EraseVocalRegion>(tuning);
        registry.Register<RestoreVocalRegions>(tuning);

        registry.Register<ReportDeviceConnection>(new DeviceConnectionHandler(_publisher));

        // Inspect itself, and the controls that only exist to be echoed while Inspect is on.
        registry.Register<SetInspectMode>(inspectMode);
        registry.Register<ReportControl>(new ReportControlHandler());

        registry.Register<TouchPlatter>(platter);
        registry.Register<TurnPlatter>(platter);
        if (transition is not null)
            registry.Register<QueueTransition>(transition);
        // How long a flung platter coasts after release (Settings ▸ Backspin release); the lifecycle saves it.
        registry.Register<SetBackspinTime>(core.BackspinFeel);
        registry.Register<SetBackspinDistance>(core.BackspinFeel);
        // Auto gain on or off (Settings ▸ Auto gain); the lifecycle saves it.
        registry.Register<SetAutoGain>(core.AutoGain);
        registry.Register<ReanalyzeSelected>(core.Loader);
        // Track List ▸ Analyse, and its stop.
        registry.Register<AnalyzeTrackList>(core.TrackListAnalysis);
        registry.Register<CancelTrackListAnalysis>(core.TrackListAnalysis);
        // Settings ▸ Import rekordbox library…; switched off, nothing handles it, so it does nothing.
        if (core.RekordboxImport is not null)
            registry.Register<Sholto.Data.RekordboxImport.ImportRekordboxLibrary>(core.RekordboxImport);

        // Set lists: writes, song analysis and their queries. Switched off, nothing handles them.
        if (core.SetLists is { } setLists)
        {
            registry.Register<SaveSetList>(setLists.Commands);
            registry.Register<SetJoins>(setLists.Commands);
            registry.Register<DeleteSetList>(setLists.Commands);
            registry.Register<AnalyzeSongs>(setLists.Analysis);
            registry.Register<CancelSongAnalysis>(setLists.Analysis);
            queries.Register<GetSetLists, Task<IReadOnlyList<SetListSummary>>>(setLists.Queries);
            queries.Register<GetSetList, Task<SetListDetail?>>(setLists.Queries);
            queries.Register<GetSongProfiles, Task<IReadOnlyList<SongProfile>>>(setLists.Queries);
            queries.Register<GetSongOverview, Task<SongOverview?>>(setLists.Queries);
        }
        if (setPlayer is not null)
        {
            registry.Register<StartSetList>(setPlayer);
            registry.Register<StopSetList>(setPlayer);
        }

        // The folders question's answer, the menu's change request and the check of a pick are the folders'.
        registry.Register<ChooseFolders>(lifecycle.Folders);
        registry.Register<ChangeFolders>(lifecycle.Folders);
        queries.Register<CheckFolders, Task<FolderCheckResult>>(lifecycle.Folders);

        // The startup questions and their answers, the menu's change requests, the saved theme and waveform style.
        registry.Register<ChooseOutputDevice>(lifecycle);
        registry.Register<ChangeOutputDevice>(lifecycle);
        registry.Register<ChooseTheme>(lifecycle);
        registry.Register<ChooseWaveformStyle>(lifecycle);

        // Each one-time hint shown is saved across launches. The count query is answered earlier, by the composition root.
        registry.Register<RecordHintShown>(_hintCounter);
    }
}
