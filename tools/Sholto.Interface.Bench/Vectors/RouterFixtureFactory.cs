using Microsoft.Extensions.Options;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Timing;
using Sholto.App.Audio.Decoding;
using SoundFlow.Enums;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>Builds the real router the way the app does, with timing off and nothing recording it.</summary>
internal sealed class RouterFixtureFactory(IOptions<GainStagingOptions> gainStaging)
{
    private readonly ICueOutputRouterFactory _routers =
        new CueOutputRouterFactory(Options.Create(new AudioTimingOptions { Enabled = false }), gainStaging);

    public AudioFormat Format(int channels) => new()
    {
        SampleRate = AudioFileDecoder.TargetSampleRate, Channels = channels, Format = SampleFormat.F32,
    };

    public CueOutputRouter Create(SfEngine engine, int channels, IReadOnlyList<IMixSource> decks) =>
        _routers.Create(engine, Format(channels), decks, masterCueActive: false, new NullMasterTap(), headphoneMix: null);
}
