using System.Runtime.InteropServices;
using System.Text;

namespace Sholto.App.Audio.Native;

/// <summary><see cref="INativeEngineApi"/> over the generated <see cref="NativeMethods"/>.</summary>
internal sealed unsafe class NativeEngineApi : INativeEngineApi
{
    private const int DeviceNameBytes = 256;
    private const int DeviceListCapacity = 64;
    private const int FaultTextBytes = 1024;

    public uint AbiVersion() => NativeMethods.sh_abi_version();

    public int StructSizes(Span<uint> sizes)
    {
        fixed (uint* first = sizes) return NativeMethods.sh_abi_sizes(first, (uint)sizes.Length);
    }

    public string LastError() => Marshal.PtrToStringUTF8((nint)NativeMethods.sh_last_error()) ?? "";

    public int Create(in sh_engine_config config, out nint engine)
    {
        sh_engine_config copy = config;
        sh_engine* created = null;
        int status = NativeMethods.sh_engine_create(&copy, &created);
        engine = (nint)created;
        return status;
    }

    public int Destroy(nint engine) => NativeMethods.sh_engine_destroy((sh_engine*)engine);

    public int ListDevices(nint engine, out IReadOnlyList<NativeDeviceInfo> devices)
    {
        var raw = new sh_device_info[DeviceListCapacity];
        uint total = 0;
        int status;
        var found = new List<NativeDeviceInfo>();
        fixed (sh_device_info* first = raw)
        {
            status = NativeMethods.sh_devices_list((sh_engine*)engine, first, (uint)raw.Length, &total);
            if (status == NativeMethods.SH_OK)
            {
                int count = (int)Math.Min(total, (uint)raw.Length);
                for (int i = 0; i < count; i++)
                {
                    var name = new ReadOnlySpan<byte>(first[i].name, DeviceNameBytes);
                    int end = name.IndexOf((byte)0);
                    found.Add(new NativeDeviceInfo(Encoding.UTF8.GetString(end < 0 ? name : name[..end]),
                        (int)first[i].max_channels, first[i].is_default != 0));
                }
            }
        }
        devices = found;
        return status;
    }

    public int StartDevice(nint engine, string name, int channels, int periodMs, int periods)
    {
        var config = new sh_device_config
        {
            struct_size = (uint)sizeof(sh_device_config),
            channels = (uint)channels,
            period_ms = (uint)periodMs,
            periods = (uint)periods,
        };
        // The last byte stays 0: the name is nul-terminated even when it has to be cut.
        var target = new Span<byte>(config.name, DeviceNameBytes - 1);
        Encoding.UTF8.GetEncoder().Convert(name, target, flush: true, out _, out _, out _);
        return NativeMethods.sh_device_start((sh_engine*)engine, &config);
    }

    public int StopDevice(nint engine) => NativeMethods.sh_device_stop((sh_engine*)engine);

    public int Render(nint engine, Span<float> interleaved, int channels)
    {
        fixed (float* first = interleaved)
            return NativeMethods.sh_render((sh_engine*)engine, first, (uint)(interleaved.Length / channels), (uint)channels);
    }

    public int LoadTrack(nint engine, int deck, sh_buffer track, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_load_track((sh_engine*)engine, (uint)deck, track, &number);
        seq = number;
        return status;
    }

    public int SwitchToStems(nint engine, int deck, ReadOnlySpan<sh_buffer> stems, bool now, out ulong seq)
    {
        ulong number = 0;
        int status;
        fixed (sh_buffer* first = stems)
            status = NativeMethods.sh_deck_switch_to_stems((sh_engine*)engine, (uint)deck, first, Flag(now), &number);
        seq = number;
        return status;
    }

    public int Unload(nint engine, int deck, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_unload((sh_engine*)engine, (uint)deck, &number);
        seq = number;
        return status;
    }

    public int Play(nint engine, int deck, bool playing, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_play((sh_engine*)engine, (uint)deck, Flag(playing), &number);
        seq = number;
        return status;
    }

    public int Seek(nint engine, int deck, long sample, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_seek((sh_engine*)engine, (uint)deck, (ulong)sample, &number);
        seq = number;
        return status;
    }

    public int SetSpeed(nint engine, int deck, float speed, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_speed((sh_engine*)engine, (uint)deck, speed, &number);
        seq = number;
        return status;
    }

    public int SetKeyLock(nint engine, int deck, bool on, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_key_lock((sh_engine*)engine, (uint)deck, Flag(on), &number);
        seq = number;
        return status;
    }

    public int SetTempoSpeed(nint engine, int deck, float speed, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_tempo_speed((sh_engine*)engine, (uint)deck, speed, &number);
        seq = number;
        return status;
    }

    public int SetLoop(nint engine, int deck, bool active, long start, long end, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_loop((sh_engine*)engine, (uint)deck, Flag(active), (ulong)start, (ulong)end, &number);
        seq = number;
        return status;
    }

    public int SetStemGain(nint engine, int deck, int stem, float gain, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_stem_gain((sh_engine*)engine, (uint)deck, (uint)stem, gain, &number);
        seq = number;
        return status;
    }

    public int SetMasterGain(nint engine, int deck, float gain, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_master_gain((sh_engine*)engine, (uint)deck, gain, &number);
        seq = number;
        return status;
    }

    public int SetCue(nint engine, int deck, bool on, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_cue((sh_engine*)engine, (uint)deck, Flag(on), &number);
        seq = number;
        return status;
    }

    public int SetEffectParam(nint engine, int deck, int effect, int param, double value, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_effect_param((sh_engine*)engine, (uint)deck, (uint)effect, (uint)param, value, &number);
        seq = number;
        return status;
    }

    public int SetEffectTempo(nint engine, int deck, double bpm, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_effect_tempo((sh_engine*)engine, (uint)deck, bpm, &number);
        seq = number;
        return status;
    }

    public int SetGrid(nint engine, int deck, bool hasGrid, double anchorSec, double beatPeriodSec, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_set_grid((sh_engine*)engine, (uint)deck, Flag(hasGrid), anchorSec, beatPeriodSec, &number);
        seq = number;
        return status;
    }

    public int ResetEffect(nint engine, int deck, uint effect, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_deck_reset_effect((sh_engine*)engine, (uint)deck, effect, &number);
        seq = number;
        return status;
    }

    public int SetMasterCue(nint engine, bool on, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_bus_set_master_cue((sh_engine*)engine, Flag(on), &number);
        seq = number;
        return status;
    }

    public int SetHeadphoneMix(nint engine, bool set, float cue, float master, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_bus_set_headphone_mix((sh_engine*)engine, Flag(set), cue, master, &number);
        seq = number;
        return status;
    }

    public int TapArm(nint engine, bool on, out ulong seq)
    {
        ulong number = 0;
        int status = NativeMethods.sh_tap_arm((sh_engine*)engine, Flag(on), &number);
        seq = number;
        return status;
    }

    public NativeDeckSnapshot ReadDeck(nint engine, int deck)
    {
        sh_deck_state* state = NativeMethods.sh_deck_state_ptr((sh_engine*)engine, (uint)deck);
        if (state is null) return default;
        ulong applied = Volatile.Read(ref state->applied_seq);
        double position = BitConverter.UInt64BitsToDouble(Volatile.Read(ref state->position_bits));
        return new NativeDeckSnapshot(applied, position, Volatile.Read(ref state->playing) != 0);
    }

    public float TakeDeckPeak(nint engine, int deck)
    {
        sh_deck_state* state = NativeMethods.sh_deck_state_ptr((sh_engine*)engine, (uint)deck);
        if (state is null) return 0f;
        return BitConverter.UInt32BitsToSingle((uint)Interlocked.Exchange(ref state->peak_bits, 0));
    }

    public NativeEngineSnapshot ReadEngine(nint engine)
    {
        sh_engine_state* state = NativeMethods.sh_engine_state_ptr((sh_engine*)engine);
        if (state is null) return default;
        ulong applied = Volatile.Read(ref state->applied_seq);
        return new NativeEngineSnapshot(applied,
            (long)Volatile.Read(ref state->over_deadline),
            (long)Volatile.Read(ref state->late),
            (long)Volatile.Read(ref state->deadline_micros),
            (long)Volatile.Read(ref state->audio_thread_id),
            Volatile.Read(ref state->faulted) != 0,
            (long)Volatile.Read(ref state->tap_captured_frames),
            (long)Volatile.Read(ref state->tap_dropped_frames));
    }

    public long ReadStampSequence(nint engine)
    {
        sh_engine_state* state = NativeMethods.sh_engine_state_ptr((sh_engine*)engine);
        return state is null ? 0 : (long)Volatile.Read(ref state->stamp_sequence);
    }

    public long ReadStampTicks(nint engine)
    {
        sh_engine_state* state = NativeMethods.sh_engine_state_ptr((sh_engine*)engine);
        return state is null ? 0 : (long)Volatile.Read(ref state->stamp_ticks);
    }

    public int ReadTiming(nint engine, Span<ulong> duration, Span<ulong> gaps, Span<double> maxMs)
    {
        fixed (ulong* d = duration)
        fixed (ulong* g = gaps)
        fixed (double* max = maxMs)
            return NativeMethods.sh_timing_snapshot((sh_engine*)engine, d, (uint)duration.Length, g, (uint)gaps.Length, max);
    }

    public int PollEvents(nint engine, Span<sh_event> events, out int count)
    {
        uint written = 0;
        int status;
        fixed (sh_event* first = events)
            status = NativeMethods.sh_events_poll((sh_engine*)engine, first, (uint)events.Length, &written);
        count = (int)written;
        return status;
    }

    public int ReadTap(nint engine, Span<float> stereo, out int frames)
    {
        uint read = 0;
        int status;
        fixed (float* first = stereo)
            status = NativeMethods.sh_tap_read((sh_engine*)engine, first, (uint)(stereo.Length / 2), &read);
        frames = (int)read;
        return status;
    }

    public string FaultText(nint engine)
    {
        var text = new byte[FaultTextBytes];
        fixed (byte* first = text)
        {
            if (NativeMethods.sh_fault_text((sh_engine*)engine, first, (uint)text.Length) != NativeMethods.SH_OK) return "";
        }
        int end = Array.IndexOf(text, (byte)0);
        return Encoding.UTF8.GetString(text, 0, end < 0 ? text.Length : end);
    }

    private uint Flag(bool on) => on ? 1u : 0u;
}
