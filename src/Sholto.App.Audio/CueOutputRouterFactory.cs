using System.Diagnostics;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Scheduling;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio;

/// <summary>Default <see cref="ICueOutputRouterFactory"/>. Reads the callback-timing options once; each router gets its own fresh
/// timing recorder (none when timing is off). The two overloads without a tap (the offline renders) give the router a
/// <see cref="NullMasterTap"/>. Routers it builds announce their audio thread to <paramref name="promoter"/> (none in the offline renders).
/// Every router, live or offline, gets the same gain staging: the headroom gain and a fresh limiter per bus from <paramref name="gainStaging"/>,
/// so Bench renders what the device plays.</summary>
public sealed class CueOutputRouterFactory(IOptions<AudioTimingOptions> timing, IOptions<GainStagingOptions> gainStaging,
    IAudioThreadPromoter? promoter = null, IAudioCallbackStamp? stamp = null) : ICueOutputRouterFactory
{
    private readonly AudioTimingOptions _timing = timing.Value;
    private readonly GainStagingOptions _gain = gainStaging.Value;
    private readonly IAudioThreadPromoter? _promoter = promoter;
    private readonly IAudioCallbackStamp? _stamp = stamp;
    private readonly IMasterTap _noTap = new NullMasterTap();

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks) =>
        new(engine, format, decks, Recorder(format), _noTap, false, null, null, Headroom, Limiter(format), Limiter(format), _stamp);

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, bool masterCueActive) =>
        new(engine, format, decks, Recorder(format), _noTap, masterCueActive, null, null, Headroom, Limiter(format), Limiter(format), _stamp);

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, bool masterCueActive,
        IMasterTap masterTap) =>
        new(engine, format, decks, Recorder(format), masterTap, masterCueActive, _promoter, null, Headroom, Limiter(format), Limiter(format), _stamp);

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, bool masterCueActive,
        IMasterTap masterTap, HeadphoneMixGains headphoneMix) =>
        new(engine, format, decks, Recorder(format), masterTap, masterCueActive, _promoter, headphoneMix, Headroom, Limiter(format), Limiter(format), _stamp);

    private float Headroom => (float)Math.Pow(10.0, _gain.HeadroomDb / 20.0);

    private PeakLimiter Limiter(AudioFormat format) =>
        new(format.SampleRate, _gain.LimiterCeilingDb, _gain.LimiterLookaheadMs, _gain.LimiterReleaseMs);

    private ICallbackTimingRecorder? Recorder(AudioFormat format) =>
        !_timing.Enabled
            ? null
            : new CallbackTimingRecorder(
                new CallbackTimingHistogram(_timing.BucketWidthMs, _timing.CallbackBucketCount),
                new CallbackTimingHistogram(_timing.BucketWidthMs, _timing.GapBucketCount),
                format.SampleRate, Stopwatch.Frequency, _timing.LateGapBufferMultiple);
}
