using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Playback;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;
using Xunit;

namespace Sholto.App.Audio.Tests.Decks;

/// <summary><see cref="SoundFlowDeckPlayback.SetLoop"/> builds the wrap crossfade's tail itself. The other tests stand in for
/// the playback, or build the tail by hand on the provider. No playback device is opened.</summary>
public sealed class SoundFlowLoopTailTests
{
    private const int Frames = 20_000;
    private const long LoopStart = 4_000;   // interleaved samples, like LoopEnd
    private const long LoopEnd = 5_000;
    private const float PastTheLoop = 0.8f;

    [Fact]
    public void Setting_a_loop_crossfades_the_wrap_with_the_audio_past_loop_out()
    {
        using var engine = new MiniAudioEngine();
        var playback = new ChainPlaybackBuilder().Build();
        playback.AttachEngine(engine, new AudioFormat { SampleRate = 48000, Channels = 2, Format = SampleFormat.F32 });

        // Silent up to loop-out and loud after it: inside the loop, only the tail can be heard.
        var drums = new float[Frames * 2];
        drums.AsSpan((int)LoopEnd).Fill(PastTheLoop);
        var silent = new float[Frames * 2];
        var stems = new StemSamples(drums, silent, silent, silent);
        playback.SwitchToStems(playback.PrepareStems(stems), stems);

        playback.SetLoop(new LoopRegion(LoopStart, LoopEnd));

        var buffer = new float[128];
        float loudest = 0;
        for (int i = 0; i < 100; i++)   // 100 buffers of 64 frames: past loop-out, then round the loop several times
        {
            playback.StemProvider!.ReadBytes(buffer);
            foreach (var sample in buffer) loudest = Math.Max(loudest, Math.Abs(sample));
        }

        Assert.True(loudest > PastTheLoop / 2, $"no crossfade tail at the wrap: loudest sample {loudest}");
        playback.Dispose();
    }
}
