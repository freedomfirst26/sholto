using Sholto.App.Analysis.Samples;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.Timing;
using Sholto.App.Audio.Tempo;
using Microsoft.Extensions.Options;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>Against <c>libsholto_engine.so</c> itself, driving sound with <c>sh_render</c>. Skipped only when the
/// library is not there.</summary>
public sealed class RealLibraryTests
{
    private const int Frames = 480;

    [Fact]
    public void Load_play_seek_and_unload_against_the_library()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "libsholto_engine.so");
        Assert.SkipUnless(File.Exists(path), "libsholto_engine.so is not built: cargo build --release, in native/");

        var api = new NativeEngineApi();
        var config = new NativeEngineConfigFactory(
            Options.Create(new GainStagingOptions()), Options.Create(new VarispeedOptions()), Options.Create(new KeyLockOptions()),
            Options.Create(new LoopOptions()), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()),
            Options.Create(new PadEffectOptions()), Options.Create(new AudioTimingOptions()),
            Options.Create(new MixRecordingOptions()));
        Assert.Null(new NativeEngineProbe(api, config).Refusal());

        var log = new RecordingLogFactory().Create("AudioEngine");
        var loans = new BufferLoans();
        var session = new NativeEngineSession(api, config.Create(), loans, log);
        var decks = new NativeDeckPlaybackFactory(session, new DeckEffectCatalog(), log);
        var deck = (NativeDeckPlayback)decks.Create(0);
        var pump = new NativeEventPump(session, decks.Built, new RecordingPromoter(), new RecordingPublisher(), log);
        var pool = new TrackingBufferPool();
        session.Create();
        try
        {
            var output = new float[Frames * 2];
            deck.LoadTrack(new AudioSamples(pool.Rent(96_000), 48000, 2));
            deck.Seek(TimeSpan.FromSeconds(0.25));
            Assert.Equal(24_000, deck.PositionSamples);

            deck.Play();
            Assert.Equal(NativeMethods.SH_OK, api.Render(session.Handle, output, 2));
            Assert.True(deck.PositionSamples > 24_000, $"position {deck.PositionSamples}");

            deck.Unload();
            Assert.Empty(pool.Returned);
            api.Render(session.Handle, output, 2);
            pump.OnFrame(DateTime.UtcNow);
            Assert.Single(pool.Returned);
            Assert.Equal(0, loans.Outstanding);
        }
        finally
        {
            session.Destroy();
        }
    }
}
