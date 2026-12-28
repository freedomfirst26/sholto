using Sholto.Data.Mixer;
using Sholto.Host.Configuration;
namespace Sholto.Host.Tests.Configuration;

/// <summary>The Host-level option defaults keep the values they had before they became options.</summary>
public class SholtoOptionsTests
{
    [Fact]
    public void Phrase_transitions_are_on_by_default() =>
        Assert.True(new Sholto.Interface.MainUI.Configuration.FeatureOptions().PhraseTransitions);

    [Fact]
    public void The_feature_flag_is_read_from_settings_json_without_a_rebuild()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sholto-features-{Guid.NewGuid():N}.json");
        try
        {
            Assert.True(new FeatureOptionsReader(new RecordingLogFactory(), new FeatureOptionsFactory(), path).Read().PhraseTransitions);
            File.WriteAllText(path, "{ \"Features\": { \"PhraseTransitions\": false } }");
            Assert.False(new FeatureOptionsReader(new RecordingLogFactory(), new FeatureOptionsFactory(), path).Read().PhraseTransitions);
            File.WriteAllText(path, "not json");
            Assert.True(new FeatureOptionsReader(new RecordingLogFactory(), new FeatureOptionsFactory(), path).Read().PhraseTransitions);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void The_rekordbox_import_is_off_by_default() =>
        Assert.False(new Sholto.Interface.MainUI.Configuration.FeatureOptions().RekordboxImport);

    [Fact]
    public void The_rekordbox_import_is_switched_on_from_settings_json()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sholto-features-{Guid.NewGuid():N}.json");
        try
        {
            var reader = new FeatureOptionsReader(new RecordingLogFactory(), new FeatureOptionsFactory(), path);
            Assert.False(reader.Read().RekordboxImport);
            File.WriteAllText(path, "{ \"Features\": { \"PhraseTransitions\": true } }");
            Assert.False(reader.Read().RekordboxImport);
            File.WriteAllText(path, "{ \"Features\": { \"RekordboxImport\": true } }");
            Assert.True(reader.Read().RekordboxImport);
            Assert.True(reader.Read().PhraseTransitions);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Set_lists_are_on_by_default_and_switched_off_from_settings_json()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sholto-features-{Guid.NewGuid():N}.json");
        try
        {
            var reader = new FeatureOptionsReader(new RecordingLogFactory(), new FeatureOptionsFactory(), path);
            Assert.True(reader.Read().SetLists);
            File.WriteAllText(path, "{ \"Features\": { \"SetLists\": false } }");
            Assert.False(reader.Read().SetLists);
            Assert.True(reader.Read().PhraseTransitions);   // on by default, and following a set needs it
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Cuda_probe_timeout_defaults_to_sixty_seconds() =>
        Assert.Equal(TimeSpan.FromSeconds(60), new StemSeparationOptions().CudaProbeTimeout);

    [Fact]
    public void The_glance_slot_and_the_platter_share_one_fallback_tempo()
    {
        var options = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions());

        Assert.Equal(120, options.Scratch.Value.FallbackBpm);
        Assert.Equal(options.Scratch.Value.FallbackBpm, options.GlanceView.Value.FallbackBpm);
    }

    [Fact]
    public void The_analysis_folder_options_default_to_a_sholto_analysis_folder_and_a_one_gibibyte_margin()
    {
        var options = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).AnalysisFolder.Value;

        Assert.Equal("Sholto Analysis", options.FolderName);
        Assert.Equal(1L << 30, options.FreeSpaceMargin);
    }

    [Fact]
    public void The_folders_panel_estimates_175_mebibytes_of_stems_per_track() =>
        Assert.Equal(175L * 1024 * 1024, new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).FoldersPanel.Value.StemBytesPerTrackEstimate);

    [Fact]
    public void The_toast_options_are_registered_at_their_defaults()
    {
        var options = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).Toast.Value;

        Assert.Equal(1800, options.BriefMilliseconds);
        Assert.Equal(6000, options.ActionMilliseconds);
    }

    [Fact]
    public void The_manual_loop_options_are_registered_at_their_defaults()
    {
        var options = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).ManualLoop.Value;

        Assert.True(options.SnapToBeat);
        Assert.Equal(0.010, options.MinLengthSec);
        Assert.Equal(0.002, options.AdjustSecsPerTick);
    }

    [Fact]
    public void Halving_a_loop_with_no_tempo_stops_at_the_manual_loop_minimum()
    {
        var options = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions());

        Assert.Equal(options.ManualLoop.Value.MinLengthSec, options.Loop.Value.MinLengthSec);
    }

    [Fact]
    public void The_memory_cue_options_are_registered_at_their_defaults()
    {
        var options = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).MemoryCue.Value;

        Assert.True(options.SnapToBeat);
        Assert.Equal(CueColour.Red, options.DefaultCueColour);
        Assert.Equal(CueColour.Orange, options.DefaultLoopColour);
        Assert.Equal(0.05, options.CallToleranceSec);
    }

    [Fact]
    public void The_rekordbox_import_options_are_registered_at_their_defaults()
    {
        var options = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).RekordboxImport.Value;

        Assert.Equal(2.0, options.DurationToleranceSec);
        Assert.Equal(0.05, options.ConstantTempoToleranceBpm);
        Assert.Equal(0.001, options.SamePointToleranceSec);
        Assert.Equal(200, options.BatchSize);
    }
}
