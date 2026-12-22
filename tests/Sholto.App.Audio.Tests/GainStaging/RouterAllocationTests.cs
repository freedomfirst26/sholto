using Microsoft.Extensions.Options;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Tests.Headphones;
using Sholto.App.Audio.Timing;
using Sholto.TestSupport.Allocation;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;
using Xunit;

namespace Sholto.App.Audio.Tests.GainStaging;

/// <summary>The router's callback allocates nothing: no boxed enumerator over the decks, no scratch growth, the limiters
/// pre-allocated. Measured on the audio-rate path with two tone sources, after a warm-up, at the app's staging.</summary>
public sealed class RouterAllocationTests(ITestOutputHelper output)
{
    private const int Frames = 960; // one 20 ms period
    private readonly ITestOutputHelper _output = output;
    private readonly MiniAudioEngine _engine = new();
    private readonly AudioFormat _stereo = new() { SampleRate = 48000, Channels = 2, Format = SampleFormat.F32 };

    private CueOutputRouter Router(int channels)
    {
        ICueOutputRouterFactory factory = new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions()));
        IMixSource[] decks =
        [
            new ToneSource(_engine, _stereo, 440, 0.9f, masterGain: 1f, cueActive: true),
            new ToneSource(_engine, _stereo, 1000, 0.9f, masterGain: 1f, cueActive: true),
        ];
        var format = new AudioFormat { SampleRate = 48000, Channels = channels, Format = SampleFormat.F32 };
        return factory.Create(_engine, format, decks, true, new NullMasterTap(), new HeadphoneMixGains(1f, 1f));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void The_router_callback_allocates_nothing(int channels)
    {
        var router = Router(channels);
        var buffer = new float[Frames * channels];
        for (int i = 0; i < 50; i++) router.Render(buffer, channels); // warm-up: JIT, tiering

        var result = new AllocationWindows(200).Measure(() => router.Render(buffer, channels));

        _output.WriteLine($"{channels}ch router callback: max {result.Bytes.Max()} B over {result.Bytes.Count} callbacks");
        Assert.Equal(0, result.AllocatingWindows);
    }

    [Fact]
    public void On_a_stereo_device_the_whole_SoundFlow_pull_allocates_nothing()
    {
        var router = Router(2);
        var buffer = new float[Frames * 2];
        for (int i = 0; i < 50; i++) { Array.Clear(buffer); router.Process(buffer, 2); }

        var result = new AllocationWindows(200).Measure(() => { Array.Clear(buffer); router.Process(buffer, 2); });

        Assert.Equal(0, result.AllocatingWindows);
    }
}
