namespace Sholto.App.Audio.Native;

/// <summary>The C interface of <c>libsholto_engine</c> in managed terms: one method per function, the same status codes.
/// The engine is its handle. A substitute stands in for the library in tests.</summary>
internal interface INativeEngineApi
{
    /// <exception cref="DllNotFoundException">The library is not there.</exception>
    uint AbiVersion();
    int StructSizes(Span<uint> sizes);
    string LastError();

    int Create(in sh_engine_config config, out nint engine);
    int Destroy(nint engine);

    int ListDevices(nint engine, out IReadOnlyList<NativeDeviceInfo> devices);
    int StartDevice(nint engine, string name, int channels, int periodMs, int periods);
    int StopDevice(nint engine);
    int Render(nint engine, Span<float> interleaved, int channels);

    int LoadTrack(nint engine, int deck, sh_buffer track, out ulong seq);
    /// <param name="stems">Drums, vocals, bass, other.</param>
    int SwitchToStems(nint engine, int deck, ReadOnlySpan<sh_buffer> stems, bool now, out ulong seq);
    int Unload(nint engine, int deck, out ulong seq);
    int Play(nint engine, int deck, bool playing, out ulong seq);
    int Seek(nint engine, int deck, long sample, out ulong seq);
    int SetSpeed(nint engine, int deck, float speed, out ulong seq);
    int SetKeyLock(nint engine, int deck, bool on, out ulong seq);
    /// <summary>The tempo fader's speed, which the beat gate follows; never a scratch's.</summary>
    int SetTempoSpeed(nint engine, int deck, float speed, out ulong seq);
    int SetLoop(nint engine, int deck, bool active, long start, long end, out ulong seq);
    int SetStemGain(nint engine, int deck, int stem, float gain, out ulong seq);
    int SetMasterGain(nint engine, int deck, float gain, out ulong seq);
    int SetCue(nint engine, int deck, bool on, out ulong seq);
    int SetEffectParam(nint engine, int deck, int effect, int param, double value, out ulong seq);
    int SetEffectTempo(nint engine, int deck, double bpm, out ulong seq);
    int SetGrid(nint engine, int deck, bool hasGrid, double anchorSec, double beatPeriodSec, out ulong seq);
    int ResetEffect(nint engine, int deck, uint effect, out ulong seq);

    int SetMasterCue(nint engine, bool on, out ulong seq);
    int SetHeadphoneMix(nint engine, bool set, float cue, float master, out ulong seq);
    int TapArm(nint engine, bool on, out ulong seq);

    NativeDeckSnapshot ReadDeck(nint engine, int deck);
    /// <summary>Takes the deck's post-fader peak, leaving 0.</summary>
    float TakeDeckPeak(nint engine, int deck);
    NativeEngineSnapshot ReadEngine(nint engine);
    long ReadStampSequence(nint engine);
    long ReadStampTicks(nint engine);
    int ReadTiming(nint engine, Span<ulong> duration, Span<ulong> gaps, Span<double> maxMs);
    int PollEvents(nint engine, Span<sh_event> events, out int count);
    int ReadTap(nint engine, Span<float> stereo, out int frames);
    string FaultText(nint engine);
}
