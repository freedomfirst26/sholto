using Microsoft.Extensions.Options;
using NAudio.Wave;
using Sholto.App.Audio.Recording;
using Sholto.App.Recording;
using Sholto.Data.Messaging;
using Sholto.Data.Recording;

using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Playback;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Tests.Recording;

/// <summary>The real recording: toggle on, the engine's buffers, toggle off, and the WAV left in the folder. The engine
/// renders 4 channels, one deck's ramp on the master and another's level on the cue (ch3-4), and the file holds ch1-2
/// only.</summary>
public sealed class MixRecordingEndToEndTests : IDisposable
{
    private const int Channels = 4;
    private const int FramesPerBuffer = 960;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sholto-rec-" + Guid.NewGuid().ToString("N"));
    private readonly CapturingPublisher _publisher = new();
    private readonly OfflineEngine _engine = new();
    private readonly MixRecording _recording;
    private readonly FakeMixRecordingFolder _chosen;

    public MixRecordingEndToEndTests()
    {
        var options = Options.Create(new MixRecordingOptions { Folder = _folder, DrainIntervalMs = 1 });
        var paths = new MixRecordingPaths(options);
        var recorder = new NativeMixRecorder(_engine.Session);
        _engine.Session.Join(recorder);
        _engine.Start();
        var master = Deck(frame => frame * 1e-5f, frame => -(frame * 1e-5f));
        var cued = Deck(_ => 0.9f, _ => 0.9f);
        cued.SetMasterGain(0);
        cued.SetCue(true);
        master.Play();
        cued.Play();
        _recording = new MixRecording(recorder, new NativeTapRingFactory(recorder), paths, _chosen = new FakeMixRecordingFolder(paths.DefaultFolder),
            new WavSinkFactory(), new MixRecordingWriterFactory(options), _publisher, new SettableFrameClock(),
            new RecordingLogFactory(), options);
    }

    public void Dispose()
    {
        _engine.Dispose();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    private void Toggle() => _recording.Handle(new ToggleMixRecording(new Origin("test", "record", "press")));

    private IDeckPlayback Deck(Func<int, float> left, Func<int, float> right)
    {
        var samples = new float[60 * FramesPerBuffer * 2];
        for (int frame = 0; frame < samples.Length / 2; frame++)
        {
            samples[frame * 2] = left(frame);
            samples[frame * 2 + 1] = right(frame);
        }
        var deck = _engine.Create(0);
        deck.LoadTrack(new AudioSamples(new PooledBuffer<float>(samples), 48000, 2));
        return deck;
    }

    /// <summary>The next buffer of the output, which the recorder hears as it is made.</summary>
    private float[] Play()
    {
        var buffer = _engine.Render(FramesPerBuffer, Channels);
        Assert.NotEqual(0f, buffer[^1]); // the cue is there, and must not reach the file
        return buffer;
    }

    [Fact]
    public void Toggling_on_and_off_leaves_a_float_wav_of_the_master()
    {
        Toggle();
        var expected = new List<float>();
        for (int i = 0; i < 50; i++)
        {
            var buffer = Play();
            for (int frame = 0; frame < FramesPerBuffer; frame++)
            {
                expected.Add(buffer[frame * Channels]);
                expected.Add(buffer[frame * Channels + 1]);
            }
        }
        Toggle();

        var stopped = Assert.Single(_publisher.Of<MixRecordingStopped>());
        Assert.Null(stopped.Reason);
        Assert.Equal(_folder, Path.GetDirectoryName(stopped.FilePath));
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}-\d{2}-\d{2}\.wav$", Path.GetFileName(stopped.FilePath));
        using var reader = new WaveFileReader(stopped.FilePath!);
        Assert.Equal(48000, reader.WaveFormat.SampleRate);
        Assert.Equal(2, reader.WaveFormat.Channels);
        Assert.Equal(WaveFormatEncoding.IeeeFloat, reader.WaveFormat.Encoding);
        Assert.Equal(32, reader.WaveFormat.BitsPerSample);
        var recorded = new List<float>();
        while (reader.ReadNextSampleFrame() is { } frame) recorded.AddRange(frame);
        Assert.Equal(expected, recorded);
    }

    [Fact]
    public void A_second_recording_in_the_same_second_gets_its_own_file()
    {
        Toggle();
        Play();
        Toggle();
        Toggle();
        Play();
        Toggle();

        var files = _publisher.Of<MixRecordingStopped>().Select(stopped => stopped.FilePath).ToList();
        Assert.Equal(2, files.Count);
        Assert.EndsWith(" (2).wav", files[1]);
        Assert.All(files, file => Assert.True(File.Exists(file)));
    }

    [Fact]
    public void A_chosen_folder_is_where_the_file_goes_and_is_created_if_missing()
    {
        var chosen = Path.Combine(_folder, "chosen", "mixes");
        _chosen.Chosen = chosen;

        Toggle();
        Play();
        Toggle();

        var stopped = Assert.Single(_publisher.Of<MixRecordingStopped>());
        Assert.Null(stopped.Reason);
        Assert.Equal(chosen, Path.GetDirectoryName(stopped.FilePath));
        Assert.True(File.Exists(stopped.FilePath));
        Assert.Empty(_publisher.Of<MixRecordingFolderUnavailable>());
    }

    [Fact]
    public void An_unwritable_chosen_folder_records_to_the_default_instead()
    {
        // A folder under a regular file can never be made, whoever runs the test (root included).
        Directory.CreateDirectory(_folder);
        var file = Path.Combine(_folder, "not-a-folder");
        File.WriteAllText(file, "");
        var unwritable = Path.Combine(file, "mixes");
        _chosen.Chosen = unwritable;

        Toggle();
        Play();
        Toggle();

        var fallback = Assert.Single(_publisher.Of<MixRecordingFolderUnavailable>());
        Assert.Equal(unwritable, fallback.Folder);
        Assert.Equal(_folder, fallback.FallbackFolder);
        var stopped = Assert.Single(_publisher.Of<MixRecordingStopped>());
        Assert.Null(stopped.Reason);
        Assert.Equal(_folder, Path.GetDirectoryName(stopped.FilePath));
        Assert.True(File.Exists(stopped.FilePath));
    }
}
