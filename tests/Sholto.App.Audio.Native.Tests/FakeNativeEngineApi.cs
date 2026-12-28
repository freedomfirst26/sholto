using Sholto.App.Audio.Native;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>The library's side of the C interface, played by hand: it numbers orders, notes them, remembers what was
/// lent, and publishes only what a test says it has applied.</summary>
internal sealed class FakeNativeEngineApi : INativeEngineApi
{
    private ulong _seq;
    private nint _created;

    /// <summary>The calls made, as short words.</summary>
    public List<string> Calls { get; } = [];
    /// <summary>A call named here returns that status instead of succeeding.</summary>
    public Dictionary<string, int> Fail { get; } = [];
    public List<sh_buffer> Lent { get; } = [];
    public Queue<sh_event> Events { get; } = new();
    public List<NativeDeviceInfo> Devices { get; } = [new("Speakers", 2, true)];
    public List<string> Opened { get; } = [];
    public HashSet<string> RefusedDevices { get; } = [];
    public NativeDeckSnapshot[] Decks { get; } = new NativeDeckSnapshot[2];
    public NativeEngineSnapshot Engine { get; set; }
    public uint Version { get; set; } = NativeMethods.SH_ABI_VERSION;
    public uint[]? Sizes { get; set; }
    public Exception? LoadFailure { get; set; }
    /// <summary>Run inside <see cref="Destroy"/>, before it returns.</summary>
    public Action? WhileDestroying { get; set; }

    public ulong LastSeq => _seq;

    public uint AbiVersion() => LoadFailure is null ? Version : throw LoadFailure;

    public int StructSizes(Span<uint> sizes)
    {
        Sizes?.CopyTo(sizes);
        return NativeMethods.SH_OK;
    }

    public string LastError() => "asked to fail";

    public int Create(in sh_engine_config config, out nint engine)
    {
        var status = Status("create");
        engine = status == NativeMethods.SH_OK ? ++_created : 0;
        if (status == NativeMethods.SH_OK) _seq = 0;
        return status;
    }

    public int Destroy(nint engine)
    {
        WhileDestroying?.Invoke();
        return Status("destroy");
    }

    public int ListDevices(nint engine, out IReadOnlyList<NativeDeviceInfo> devices)
    {
        devices = Devices;
        return Status("devices");
    }

    public int StartDevice(nint engine, string name, int channels, int periodMs, int periods)
    {
        Opened.Add($"{name} {channels}ch");
        return RefusedDevices.Contains(name) ? NativeMethods.SH_ERR_DEVICE : Status("start");
    }

    public int StopDevice(nint engine) => Status("stop");

    public int Render(nint engine, Span<float> interleaved, int channels) => Status("render");

    public int LoadTrack(nint engine, int deck, sh_buffer track, out ulong seq)
    {
        var status = Order($"load {deck}", "load", out seq);
        if (status == NativeMethods.SH_OK) Lent.Add(track);
        return status;
    }

    public int SwitchToStems(nint engine, int deck, ReadOnlySpan<sh_buffer> stems, bool now, out ulong seq)
    {
        var status = Order($"switch {deck} now={now}", "switch", out seq);
        if (status == NativeMethods.SH_OK) Lent.AddRange(stems.ToArray());
        return status;
    }

    public int Unload(nint engine, int deck, out ulong seq) => Order($"unload {deck}", "unload", out seq);
    public int Play(nint engine, int deck, bool playing, out ulong seq) => Order($"play {deck} {playing}", "play", out seq);
    public int Seek(nint engine, int deck, long sample, out ulong seq) => Order($"seek {deck} {sample}", "seek", out seq);
    public int SetSpeed(nint engine, int deck, float speed, out ulong seq) => Order(FormattableString.Invariant($"speed {deck} {speed}"), "speed", out seq);
    public int SetTempoSpeed(nint engine, int deck, float speed, out ulong seq) => Order(FormattableString.Invariant($"tempo-speed {deck} {speed}"), "tempo-speed", out seq);
    public int SetKeyLock(nint engine, int deck, bool on, out ulong seq) => Order($"keylock {deck} {on}", "keylock", out seq);
    public int SetLoop(nint engine, int deck, bool active, long start, long end, out ulong seq) => Order($"loop {deck} {active} {start} {end}", "loop", out seq);
    public int SetStemGain(nint engine, int deck, int stem, float gain, out ulong seq) => Order(FormattableString.Invariant($"gain {deck} {stem} {gain}"), "gain", out seq);
    public int SetMasterGain(nint engine, int deck, float gain, out ulong seq) => Order(FormattableString.Invariant($"master-gain {deck} {gain}"), "master-gain", out seq);
    public int SetCue(nint engine, int deck, bool on, out ulong seq) => Order($"cue {deck} {on}", "cue", out seq);
    public int SetEffectParam(nint engine, int deck, int effect, int param, double value, out ulong seq) => Order(FormattableString.Invariant($"param {deck} {effect} {param} {value}"), "param", out seq);
    public int SetEffectTempo(nint engine, int deck, double bpm, out ulong seq) => Order(FormattableString.Invariant($"tempo {deck} {bpm}"), "tempo", out seq);
    public int SetGrid(nint engine, int deck, bool hasGrid, double anchorSec, double beatPeriodSec, out ulong seq) => Order($"grid {deck}", "grid", out seq);
    public int ResetEffect(nint engine, int deck, uint effect, out ulong seq) => Order($"reset {deck} {effect}", "reset", out seq);
    public int SetMasterCue(nint engine, bool on, out ulong seq) => Order($"master-cue {on}", "master-cue", out seq);
    public int SetHeadphoneMix(nint engine, bool set, float cue, float master, out ulong seq) => Order("headphones", "headphones", out seq);
    public int TapArm(nint engine, bool on, out ulong seq) => Order($"tap {on}", "tap", out seq);

    public NativeDeckSnapshot ReadDeck(nint engine, int deck) => Decks[deck];
    public float TakeDeckPeak(nint engine, int deck) => 0f;
    public NativeEngineSnapshot ReadEngine(nint engine) => Engine;
    public long ReadStampSequence(nint engine) => 0;
    public long ReadStampTicks(nint engine) => 0;
    public int ReadTiming(nint engine, Span<ulong> duration, Span<ulong> gaps, Span<double> maxMs) => NativeMethods.SH_OK;

    public int PollEvents(nint engine, Span<sh_event> events, out int count)
    {
        count = 0;
        while (count < events.Length && Events.Count > 0) events[count++] = Events.Dequeue();
        return NativeMethods.SH_OK;
    }

    public int ReadTap(nint engine, Span<float> stereo, out int frames)
    {
        frames = stereo.Length / 2;
        return NativeMethods.SH_OK;
    }

    public string FaultText(nint engine) => "a planted fault";

    /// <summary>The sound thread lets go of everything lent so far.</summary>
    public void ReleaseAll()
    {
        foreach (var buffer in Lent)
            Events.Enqueue(new sh_event { kind = NativeMethods.SH_EV_BUFFER_RELEASED, a = buffer.id });
    }

    private int Status(string call) => Fail.TryGetValue(call, out var status) ? status : NativeMethods.SH_OK;

    private int Order(string entry, string call, out ulong seq)
    {
        Calls.Add(entry);
        var status = Status(call);
        seq = status == NativeMethods.SH_OK ? ++_seq : 0;
        return status;
    }
}
