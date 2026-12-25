# Rust sound engine for Sholto: the plan

25 December 2026. Planning only: nothing here has been built, and no repository was changed. Source read: `/home/claude/work-testers-dev` (develop). What was and was not read in full is listed in Appendix A.

---

## Summary (one page)

**The idea.** Move only the code that makes sound, about 4,500 lines of C#, into a small Rust library that runs inside the same app. Everything else stays C#: screens, decks' decisions, library, analysis, AI bridge. C# sends the library short orders ("play", "this speed", "this EQ"); the library plays, and reports where each deck is.

```
controller -> C# app (screens, decisions, library) --orders--> Rust engine --> sound card
                                                  <--position--
```

**Why it would help.** Today the .NET runtime sometimes stops every thread, the sound thread too. A Rust thread in the same app is not stopped. I tested that here: while .NET paused for 36 to 40 ms, a C# thread stopped for all of it and the Rust thread's longest gap was 2.7 to 4.7 ms, which is this machine's own jitter.

**Build it only if the gate says so.** Phase 0 is a set of measurements on your PC with exact commands (section 2). It needs about three sets of playing. The rule: build if Sholto shows late sound callbacks at today's setting, or if you want less delay when scratching and .NET cannot hold a small buffer while a bare Rust probe can.

**What gets built, in order.**

| Wave | What | Packages | Most agents at once |
|---|---|---|---|
| 0 | The gate: stop logging, a hardware probe, your measurements | 3 | 2 |
| 1 | Groundwork: a clean seam in the C# code, reference recordings, the Rust project | 5 | 5 |
| 2 | The sound maths in Rust, piece by piece | 8 | 6 |
| 3 | Putting it together: the engine, the C# side, packaging | 5 | 4 |
| 4 | Proof: same sound, no crashes, long runs under load | 4 | 4 |
| 5 | Your trial on the FLX4, then the switch | 2 | 1 |

**Safety.** Both engines ship side by side. A setting picks one; the old one stays the default until you say otherwise. Going back is changing the setting. The C# engine is removed only after one full release on the new one.

**What is not sped up by more agents.** The seam in the C# deck code (one agent), assembling the engine (one), chasing the last differences in sound (one), and your own listening.

**Top risks.** (1) Small differences in behaviour that take long to find. (2) Sharing track memory between the two languages: a mistake there closes the app. (3) Two engines to keep in step until one is removed, so sound features should pause meanwhile. (4) The library must be built for older Linux versions or it will not load.

**Only you can judge.** Scratch and jog feel, delay in the headphones, and whether a whole set on the FLX4 sounds and behaves the same.

**Your questions** (section 13): do you want less delay or only insurance; the oldest Linux to support; whether sound features can pause; whether to ship both engines for a release.

**The wider roadmap** (section 14): if Sholto ever left C#, nine slices in order. Only the first is worth doing for its own sake. Two sensible places to stop for good: after the sound engine, and after decoding.

---

## 1. What the reading found

Facts the design rests on. File references are under `src/`.

1. **The sound path is a SoundFlow graph in .NET.** miniaudio's device thread calls SoundFlow, which calls `CueOutputRouter.Render` (`Sholto.App.Audio/Output/CueOutputRouter.cs:123`). The router pulls each deck's SoundFlow `Mixer`, which pulls a `SoundPlayer`, which reads `HandoverFeed`, which reads `ScratchDataProvider` or `StemMixDataProvider`. The deck's ten effects run as modifiers on its mixer.
2. **Control logic is already separate from sound.** `DeckTempo`, `DeckLooping`, `DeckBeatgrid`, `StemControl`, `DeckMixer`'s knob curves, and everything in `Sholto.App` run on the app thread and hand numbers to the sound side through `Volatile.Write`. That is the natural cut.
3. **`Sholto.App` reaches sound only through ports.** 35 files use the audio namespace, all through `IDeckPorts` and `AudioEngine`. But the ports leak SoundFlow types (`IEngineDeck.AttachEngine(SfEngine, AudioFormat)`, `IMixSource.Component`, `ITrackLoading.AttachEngine`), and `AudioOutput`, `MasterCueOutput` and `IAudioEngineFactory` name the concrete `AudioEngine`.
4. **The app thread expects to read back what it just wrote.** `Position` returns a pending seek at once (`ScratchDataProvider.cs`, `Position` getter); `DeckSession` reads `Loading.IsPlaying` straight after `Transport.Play()`; `MagnetLock` reads positions several times a frame. A queue to another thread must keep that.
5. **Loops exist only on the stem path** (`DeckLooping.cs:63`). Key lock and varispeed run once per deck on the summed stems.
6. **The live app never streams from disk.** `LoadStreaming` is called only by Bench. `TrackLoader` decodes into a pooled buffer and calls `LoadTrack`.
7. **A golden test harness exists** (`tests/Sholto.App.Audio.Golden`, `tools/Sholto.Interface.Bench/Rendering`). Five of six scenarios are compared bit for bit; the filter within 1e-4 because it calls the system maths library. It does **not** cover stems, loops or key lock.
8. **SoundFlow does more than play.** It decodes FLAC as a fallback (`FlacDecodeStrategy`) and lists devices (`MiniAudioOutputEnumerator`). It bundles miniaudio 0.11.24.
9. **PipeWire routing is done from C# by running `pactl` and `pw-link`**, finding Sholto's stream by process id and port label, after setting `PULSE_PROP` before the device context is created (`AudioEngine.cs:72`).
10. **Project boundaries do not match the cut.** `Sholto.App.Audio` also holds analysis orchestration (`Loading/TrackAnalysisRun.cs`, 566 lines), batch analysis, decoding, PipeWire, dropout watching. Of its 12,694 lines, 4,534 move, 3,146 are split, 4,919 stay and 95 stay only while the C# engine exists.

### What the sound callback calls in .NET today

Every item below would break the rule "the sound thread never enters .NET", so each needs a replacement.

| Today, on the sound thread | Where | Replacement |
|---|---|---|
| SoundFlow `Process` for device mixer, router, deck mixer, player (allocates 80 bytes a callback on four channels) | SoundFlow | Rust render loop |
| `HandoverFeed.ReadBytes`, provider `ReadBytes` | `Output/HandoverFeed.cs`, providers | Rust deck source |
| `EndOfStreamReached?.Invoke` | both providers | event queue out |
| `TransEffect` calling two delegates for position and speed | `Effects/TransEffect.cs:105` | engine reads its own position |
| `IMixSource.ReportPostFaderPeak` (compare-and-swap) | `Decks/DeckMixer.cs` | atomic in shared state |
| `IMasterTap.Write` into `StereoSampleRing` | `Recording/MixRecorder.cs` | Rust ring; C# writer thread drains it |
| `CallbackTimingRecorder` (also reads `GC.GetAllocatedBytesForCurrentThread`) | `Timing/` | Rust histograms in shared state |
| `AudioCallbackStamp.Begin/End` | `Timing/AudioCallbackStamp.cs` | same seqlock, written by Rust |
| `IAudioThreadPromoter.Announce` (queues work on the thread pool) | `Scheduling/AudioThreadPromoter.cs` | Rust publishes its thread id; C# promotes from its own thread |
| `Stopwatch.GetTimestamp` | router | `clock_gettime(CLOCK_MONOTONIC)` in Rust (same clock; pinned by a test) |
| Disposal of a retired provider inside `ApplyPending` | `Output/HandoverFeed.cs:40` | release event; C# frees on its own thread |
| The JIT, the first time any of the above runs | runtime | none needed |

---

## 2. Phase 0: the gate

**Position: nothing after this section is built unless the gate says build.**

### 2.1 What can be measured today, without new code

Sholto already logs one `[AudioTiming]` line a minute (callbacks, callbacks over the deadline, callback time, wake-up gap, late wake-ups, garbage-collection pause in that minute, collection counts) and one `[AudioPriority]` line at start. `SHOLTO_AUDIO_PERIOD_MS` sets the buffer period (5 to 200, default 20).

What it cannot show: the longest single stop, and stops that are not garbage collection (I measured 13 to 36 ms stops from the run-time compiler on a cloud machine). Package G0 adds that. The gate can start without it.

### 2.2 Checklist for the maintainer

Run from the folder Sholto is installed in. Each run: play a normal set for 60 minutes with the FLX4, loading tracks on both decks, with stems, some scratching. Close other heavy apps.

1. **Check priority first.** Start Sholto and look for the priority line:
   ```bash
   ./Sholto 2>&1 | tee ~/gate-a.log
   grep -F "[AudioPriority]" ~/gate-a.log
   ```
   It must say `is real-time (SCHED_RR ...)`. If it says `left at normal priority`, fix that first (rtkit); every number below is meaningless without it.
2. **Run A, today's setting.** Play the 60-minute set in that same run. Afterwards:
   ```bash
   grep -F "[AudioTiming]" ~/gate-a.log | tail -n 1
   grep -F "[Dropout]" ~/gate-a.log | wc -l
   ```
3. **Run B, half the buffer.**
   ```bash
   SHOLTO_AUDIO_PERIOD_MS=10 ./Sholto 2>&1 | tee ~/gate-b.log
   ```
4. **Run C, a quarter.**
   ```bash
   SHOLTO_AUDIO_PERIOD_MS=5 ./Sholto 2>&1 | tee ~/gate-c.log
   ```
5. **Run D, a quarter with the best .NET settings.** These are runtime switches; no rebuild.
   ```bash
   DOTNET_TieredCompilation=0 DOTNET_GCgen0size=0x1000000 SHOLTO_AUDIO_PERIOD_MS=5 ./Sholto 2>&1 | tee ~/gate-d.log
   ```
   `TieredCompilation=0` removes the compiler stops I measured (start-up gets slower). `GCgen0size=0x1000000` (16 MB) made pauses shorter and more frequent in my tests.
6. **Run E, the Rust probe at a quarter** (package G1), while Sholto is closed:
   ```bash
   ./sholto-rt-probe --period-ms 5 --minutes 30 | tee ~/gate-e.log
   ```
   It opens the same sound card the same way and plays silence. It shows what your PC can do with no .NET at all.
7. **Send the six lines** (the last `[AudioTiming]` line of A to D, the dropout counts, the probe's summary) to the coordinator. Say whether you heard any dropout and in which run, and whether scratching felt different in B, C or D.

From each `[AudioTiming]` line the numbers that matter are: `late` (wake-ups later than three buffers), `wake-up gap ... max`, and `GC pause ... total`.

### 2.3 Go or no-go

| # | Measure | Build | Do not build |
|---|---|---|---|
| 1 | Run A: late wake-ups in 60 min | 1 or more, in two of three sets | 0 in three sets |
| 2 | Run A: longest wake-up gap | over 60 ms | 40 ms or less |
| 3 | Run D: longest wake-up gap, and late wake-ups | over 10 ms, or any late | 10 ms or less and 0 late |
| 4 | Run E: the probe's longest gap | 5 ms or less | over 10 ms |
| 5 | You want less delay for scratching | yes | no |

**Rule.**
- **Build for reliability** if row 1 or row 2 says build.
- **Build for less delay** if row 5 is yes and row 3 says build and row 4 says build. (.NET cannot hold the small buffer; your PC can.)
- **Otherwise do not build.** If run D was clean, ship those settings instead: that is a few lines of project file and one options change.
- If row 4 says do not build, Rust cannot reduce delay on this PC; it could only be insurance. Decide on rows 1 and 2 alone.

Between the two columns (for example a longest gap of 50 ms) the result is "unclear": repeat the run once before deciding.

### 2.4 The spike already done

The riskiest assumption was that a native thread inside the .NET process is left alone by the runtime's stops. I built it: a Rust library with one thread, loaded by a C# program that allocates hard (`/home/claude/langbench/eval/spike`).

| 10 s run | .NET paused | C# thread's longest stop | Rust thread's longest gap |
|---|---|---|---|
| 1 | 36 ms | 36.1 ms | 2.70 ms |
| 2 | 40 ms | 40.5 ms | 4.43 ms |
| 3 (thread sleeping between blocks) | 38 ms | 38.2 ms | 4.67 ms |

Two cores, three busy threads, no pinning, so 2 to 5 ms is scheduling. The same build also proved the tooling: crates download in this workspace, and csbindgen generates the C# declarations from the Rust source.

The next riskiest assumption, that the maintainer's PC and PipeWire can hold a 5 ms period at all, cannot be tested here. Package G1 tests it.

---

## 3. The boundary

Rule used: **what runs once per buffer or per sample moves; what runs when a hand moves or once per screen frame stays.** Line counts are today's C#.

| Topic | Decision | Why |
|---|---|---|
| Decks and transport | Play, pause, seek, position, end of track: **Rust** (it replaces SoundFlow's `SoundPlayer`). `TransportControl` (61 lines) stays as the caller. | The playhead advances on the sound thread. |
| Varispeed | **Rust.** `PolyphaseSincReader` (271), `SincKernel` (91). | Per sample. |
| Key lock | **Rust.** `KeyLockStretcher` (229), both grain sources (196). | Per sample. |
| Scratch | The sound of it is varispeed: **Rust.** Platter physics stay **C#**: `ScratchEngine` (268), `Platter`, `PlatterTickWindow`, `JogSeek`, `DeckScratch` arbitration (121). | Physics run once per screen frame from controller messages. Moving them is roadmap slice 2, not this plan. |
| Stems mixing | **Rust.** `StemMixDataProvider` (544), loop crossfade and fade-in helpers (165). `StemControl` (103, group to four gains, kill curve) stays C#. | Summing is per sample; the curve is per knob turn. |
| EQ, filter, effects | Sound part **Rust**: EQ (271), colour filter (241), echo, roll, crush, trans, reverb, flanger, filter sweep, trim, output stage (about 1,500). Parameter meaning (what a knob value does) also in Rust, computed on the caller's thread inside the call, as C# does today. C# keeps a table of effect ids and ranges for the pads. | One place for each effect's rules. |
| Limiter | **Rust.** `PeakLimiter` (144). | Per sample. |
| Auto gain | Stays **C#**: `DeckAutoGain` (123) ramps once per frame and sets TRIM's auto-gain value. | It is a decision from loudness analysis. |
| Mixer and headphone cue | Bus maths **Rust** (`CueOutputRouter`, 269). Crossfader curve, channel gain, cue switches, MIX knob curve stay C# (`MixerSession`, `DeckGain`, `CueRouting`, `MasterCueOutput`). | C# sends one gain per deck, as today. |
| Recording tap | The ring moves to **Rust**; the audio thread fills it. C#'s writer thread drains it through a call and writes the WAV as today (`MixRecordingWriter`, `WavSink` stay). | No file writing on the sound thread, in either language. |
| Phrase-timed starts | Stay **C#** (`TransitionConductor`, `DeckGain.HeldForStart`). Orders carry a spare "at frame" field so starts could be sample-exact later. Not used in version 1. | Same behaviour first. |
| Loops | Where a loop sits: **C#** (`DeckLooping`, 398; `ManualLoopControl`). The wrap, its crossfade and the tail copy: **Rust**. | The tail copy is the one allocation C# makes for the sound side today; Rust takes it from a fixed pool. |
| Meters | Peak per deck measured in **Rust**, read from shared memory by C# (`DeckLevelPublisher`). | |
| Dropout timing | Histograms and late counts in **Rust**. Reporting, the dropout events and the PipeWire watcher stay **C#** (`Timing/` reporters, `Dropouts/`). | |
| Decoding | Stays **C#** (`Decoding/`, 560). | Not on the sound thread. Roadmap slice 3. |
| PipeWire routing | Stays **C#** (`PipeWire/`, 453). | It runs `pactl` and `pw-link`; it only needs Sholto's process id, which does not change. |
| Output device choice | Stays **C#** (`OutputDeviceChooser`, 162). Listing devices gets a Rust call so names match what Rust opens. | |
| Thread priority | Stays **C#** (`AudioThreadPromoter`, rtkit through `busctl`). Rust publishes the thread id. | Starting a process must not happen on the sound thread. |

**miniaudio is driven from Rust.** The same version SoundFlow bundles, 0.11.24, as one C file compiled into the library (public domain or MIT-0). Same backend (PulseAudio on PipeWire), same channel map, same period settings, so the PipeWire port labels the router relies on (`ControllerChannelLinks`) stay valid. cpal was considered and rejected for version 1: a different backend would change stream names, ports and buffering at the same time as everything else.

**SoundFlow stays while the C# engine exists.** It is the C# engine, the FLAC fallback decoder, and Bench's streaming load. When the C# engine is removed, the FLAC fallback goes to ffmpeg alone (already the first choice) and the package can be dropped. That is a decision for then.

**Sizes.** 4,534 lines move (39 files), 3,146 are split (28 files), 4,919 stay (129 files), 95 stay only for the C# engine (4 files). The 6 small files of `Sholto.App.Dsp` (109 lines) stay and are copied in Rust. Appendix A lists every file.

---

## 4. The join between the two languages

### 4.1 Principles

1. **One direction of calls.** C# calls Rust. Rust never calls C#. No callbacks, no function pointers handed in.
2. **Orders in through a queue.** Fixed-size plain structs, one writer side (C#, guarded by a small lock on the C# side since more than one .NET thread may send), one reader (the sound thread). The sound thread applies them at the top of each buffer, which is exactly when today's code reads its `Volatile` fields.
3. **State out through shared memory.** A block of plain integers that the sound thread writes atomically and C# reads directly, with no call at all. The position stamp keeps today's seqlock.
4. **Rare events out through a second queue** (end of track, buffer released, fault, order dropped), drained by C# once per frame.
5. **Every order has a sequence number; state says which was applied last.** The C# deck keeps a shadow (pending seek target, play state) and answers from it until the engine has caught up. That keeps finding 4 of section 1 true.
6. **C# owns track memory.** Rust borrows it between "attach" and the "released" event. C# keeps the array pinned and its pool reference held until then.
7. **Versioned and self-checking.** One version number; the size of every shared struct is checked at start. A mismatch means the Rust engine is refused and the C# engine is used.

### 4.2 Draft C ABI

Names and layouts are a draft to be frozen by package W2-D. All functions return `int32_t` (0 ok, negative `SH_ERR_*`) unless noted. All are safe to call from any non-sound thread.

```c
/* ---- version ---- */
#define SH_ABI_VERSION 1
uint32_t sh_abi_version(void);
/* sizes of every shared struct, for the start-up check */
int32_t  sh_abi_sizes(uint32_t* out_sizes, uint32_t count);

/* ---- errors ---- */
enum { SH_OK = 0, SH_ERR_ARG = -1, SH_ERR_STATE = -2, SH_ERR_QUEUE_FULL = -3,
       SH_ERR_DEVICE = -4, SH_ERR_FAULTED = -5, SH_ERR_VERSION = -6, SH_ERR_PANIC = -7 };
/* last error text for the calling thread; valid until its next call */
const char* sh_last_error(void);

/* ---- engine ---- */
typedef struct sh_engine sh_engine;               /* opaque */
typedef struct {
  uint32_t struct_size, sample_rate, deck_count, max_block_frames;
  uint32_t tap_ring_frames;                       /* recording ring */
  float    headroom_gain, limiter_ceiling_db, limiter_lookahead_ms, limiter_release_ms;
  /* options read once: varispeed (max speed, taps, phases, cutoff, beta), key lock (window, search,
     decimation, min, max speed), loop fade ms, trim max dB, drive reference, pad-effect values,
     timing (bucket width, bucket counts, late multiple) */
  sh_options options;
} sh_engine_config;
int32_t sh_engine_create(const sh_engine_config*, sh_engine** out);
int32_t sh_engine_destroy(sh_engine*);            /* stops the device first */

/* ---- device ---- */
typedef struct { char name[256]; uint32_t max_channels; uint32_t is_default; } sh_device_info;
int32_t sh_devices_list(sh_engine*, sh_device_info* out, uint32_t capacity, uint32_t* out_count);
typedef struct { uint32_t struct_size; char name[256]; uint32_t channels, period_ms, periods; } sh_device_config;
int32_t sh_device_start(sh_engine*, const sh_device_config*);
int32_t sh_device_stop(sh_engine*);

/* ---- offline render: the same code path with no device, for tests and Bench ---- */
int32_t sh_render(sh_engine*, float* interleaved, uint32_t frames, uint32_t channels);

/* ---- buffers: borrowed from the caller until SH_EV_BUFFER_RELEASED carries the same id ---- */
typedef struct { uint64_t id; const float* samples; uint64_t sample_count; } sh_buffer;  /* interleaved stereo */
int32_t sh_deck_load_track(sh_engine*, uint32_t deck, sh_buffer track, uint64_t* out_seq);
int32_t sh_deck_switch_to_stems(sh_engine*, uint32_t deck, const sh_buffer stems[4], uint32_t now, uint64_t* out_seq);
int32_t sh_deck_unload(sh_engine*, uint32_t deck, uint64_t* out_seq);

/* ---- orders: each returns the sequence number it was given ---- */
int32_t sh_deck_play(sh_engine*, uint32_t deck, uint32_t playing, uint64_t* out_seq);
int32_t sh_deck_seek(sh_engine*, uint32_t deck, uint64_t sample, uint64_t* out_seq);
int32_t sh_deck_set_speed(sh_engine*, uint32_t deck, float speed, uint64_t* out_seq);
int32_t sh_deck_set_key_lock(sh_engine*, uint32_t deck, uint32_t on, uint64_t* out_seq);
int32_t sh_deck_set_loop(sh_engine*, uint32_t deck, uint32_t active, uint64_t start_sample, uint64_t end_sample, uint64_t* out_seq);
int32_t sh_deck_set_stem_gain(sh_engine*, uint32_t deck, uint32_t stem, float gain, uint64_t* out_seq);
int32_t sh_deck_set_master_gain(sh_engine*, uint32_t deck, float gain, uint64_t* out_seq);
int32_t sh_deck_set_cue(sh_engine*, uint32_t deck, uint32_t on, uint64_t* out_seq);
int32_t sh_deck_set_effect_param(sh_engine*, uint32_t deck, uint32_t effect, uint32_t param, double value, uint64_t* out_seq);
int32_t sh_deck_set_effect_tempo(sh_engine*, uint32_t deck, double bpm, uint64_t* out_seq);
int32_t sh_deck_set_grid(sh_engine*, uint32_t deck, uint32_t has_grid, double anchor_sec, double beat_period_sec, uint64_t* out_seq);
int32_t sh_deck_reset_effect(sh_engine*, uint32_t deck, uint32_t effect /* or SH_ALL_EFFECTS */, uint64_t* out_seq);
int32_t sh_bus_set_master_cue(sh_engine*, uint32_t on, uint64_t* out_seq);
int32_t sh_bus_set_headphone_mix(sh_engine*, uint32_t set, float cue, float master, uint64_t* out_seq);
int32_t sh_tap_arm(sh_engine*, uint32_t on, uint64_t* out_seq);

/* ---- effect table: for the C# catalogue test ---- */
typedef struct { uint32_t effect, param; double min, max, def; uint32_t curve; } sh_effect_param_info;
int32_t sh_effect_params(sh_effect_param_info* out, uint32_t capacity, uint32_t* out_count);

/* ---- state: pointers stay valid until sh_engine_destroy; fields are read atomically ---- */
typedef struct {            /* one per deck; every field is 8 bytes */
  uint64_t applied_seq;     /* last order applied for this deck */
  uint64_t position_bits;   /* double: interleaved-sample position */
  uint64_t playing;         /* 0 or 1 */
  uint64_t loaded;          /* 0 none, 1 track, 2 stems */
  uint64_t length_samples;
  uint64_t peak_bits;       /* float: largest post-fader peak since taken; reader exchanges with 0 */
  uint64_t stretched;       /* key lock path in use this buffer */
} sh_deck_state;
typedef struct {
  uint64_t stamp_sequence;  /* odd while a callback runs */
  uint64_t stamp_ticks;     /* CLOCK_MONOTONIC ns at the end of the last callback */
  uint64_t callbacks, over_deadline, late, deadline_micros;
  uint64_t audio_thread_id; /* Linux tid, 0 until the first callback */
  uint64_t faulted;         /* 1 after a caught panic: output is silence until restart */
  uint64_t orders_dropped, tap_captured_frames, tap_dropped_frames;
  uint64_t applied_seq;     /* last bus-level order applied */
} sh_engine_state;
const sh_engine_state* sh_engine_state_ptr(sh_engine*);
const sh_deck_state*   sh_deck_state_ptr(sh_engine*, uint32_t deck);
/* histogram copy-out (allocation is the caller's) */
int32_t sh_timing_snapshot(sh_engine*, uint64_t* duration_buckets, uint32_t d_count,
                           uint64_t* gap_buckets, uint32_t g_count, double* out_max_ms /* [2] */);
uint64_t sh_now_ticks(void);  /* the engine's clock, for the test against Stopwatch */

/* ---- events and tap ---- */
enum { SH_EV_END_OF_TRACK = 1, SH_EV_BUFFER_RELEASED = 2, SH_EV_FAULT = 3, SH_EV_ORDER_DROPPED = 4, SH_EV_DEVICE_LOST = 5 };
typedef struct { uint32_t kind, deck; uint64_t a, b; } sh_event;   /* BUFFER_RELEASED: a = buffer id */
int32_t sh_events_poll(sh_engine*, sh_event* out, uint32_t capacity, uint32_t* out_count);
int32_t sh_tap_read(sh_engine*, float* stereo, uint32_t capacity_frames, uint32_t* out_frames);
int32_t sh_fault_text(sh_engine*, char* out, uint32_t capacity);
```

**Ownership.**
- `sh_engine`: created and destroyed by C#. One at a time per process is enough; nothing global.
- Buffers: C# pins the array (`GCHandle`, pinned) and holds its pool reference. After `sh_deck_unload`, a later load, or a stem switch, the sound thread stops reading the old buffer at a buffer edge and queues `SH_EV_BUFFER_RELEASED`. Only then does C# unpin and release. `sh_engine_destroy` releases everything it still holds before returning.
- State pointers: owned by the engine, read-only for C#, except `peak_bits`, which C# exchanges with zero.
- Strings in: copied by Rust during the call. Strings out: into caller-provided storage.

**Order application.** At the start of each buffer the sound thread drains the queue. Orders for one deck are applied in order. A full queue returns `SH_ERR_QUEUE_FULL` to the caller, never blocks; capacity 4,096 orders, against about 300 a second from two jog wheels and a frame tick.

**Panics.** The library is built to unwind. Every exported function, and the device callback, wraps its body in `catch_unwind`.
- In an exported function: return `SH_ERR_PANIC`, text through `sh_last_error`.
- In the callback: fill the buffer with silence, set `faulted`, queue `SH_EV_FAULT`, and render silence from then on. C# logs the text, tells the DJ, and can restart the output (the existing device-switch path builds a fresh engine).
- A panic never crosses into C# and never aborts the process.

**Versioning.** `SH_ABI_VERSION` goes up on any change to a struct or function. C# checks the version and every struct size at start; on mismatch it logs and uses the C# engine. New fields go at the end; `struct_size` lets an older caller be detected.

### 4.3 Hand-written P/Invoke or generated

| | Hand-written | Generated (csbindgen 1.9.8, MIT) |
|---|---|---|
| Source of truth | Two files that must agree | The Rust source |
| A wrong layout | Found at run time, perhaps as corrupted memory | Cannot happen for generated structs |
| Cost | About 30 functions and 8 structs by hand, and again on every change | A build script; checked in this session |
| Limits found | None | It does not know Rust's atomic types |

**Choice: generated**, with three rules.
1. The shared state structs are declared with plain `u64` fields (as drafted above); Rust accesses them through atomics of the same layout, and a compile-time assertion checks sizes and offsets.
2. The generated file `src/Sholto.App.Audio.Native/NativeMethods.g.cs` is **committed**, so C# agents and CI never need cargo to compile C#. CI fails if regenerating changes it.
3. A thin hand-written layer sits on top (safe handles, spans, the shadow state). That is the only C# that touches pointers.

Reading state uses no call at all. Small calls (`sh_deck_set_speed`) are ordinary P/Invokes; SuppressGCTransition is not used (Microsoft's conditions for it include no locks, and the order queue's writer side takes one).

---

## 5. Real-time rules for the Rust side

Three crates under `native/`:

- **`sholto-dsp`**: all per-sample code. `#![no_std]`, no `alloc`, `#![forbid(unsafe_code)]`.
- **`sholto-engine`**: the engine, the queues, the device, the C ABI. The only crate with `unsafe`.
- **`sholto-engine-cli`**: plays a scenario script to a WAV with no device and no .NET. Used by the tests and by agents in cloud workspaces.

| Rule | Enforced by | Automatic? |
|---|---|---|
| No allocation in sound code | `sholto-dsp` has no allocator to call: it does not compile. For the engine crate's callback: tests run under `assert_no_alloc` (1.1.2, BSD-1-Clause), which aborts on any allocation inside the callback. | Yes, at compile time and in tests |
| No locks, no blocking, no files | `sholto-dsp` has no `std`: no mutex, no thread, no file exists to call. Engine callback: a CI job under RealtimeSanitizer through `rtsan-standalone` (0.3.0, Apache-2.0, Linux). Because that crate is young, the job starts as report-only and becomes required once it has run clean for the whole of wave 4. | Yes, with that caveat |
| No panics | Clippy lints denied in `sholto-dsp` and in the engine's callback module: `indexing_slicing`, `unwrap_used`, `expect_used`, `panic`, `arithmetic_side_effects` where practical. Plus `catch_unwind` at the boundary as the net. | Yes |
| Denormals | The Rust code keeps the C# code's explicit flush-to-zero steps (so offline output matches). On the device thread, flush-to-zero and denormals-are-zero are also set in the callback wrapper, restored on exit. | Yes; pinned by a test that feeds a decaying tail and checks the time per block |
| No call into .NET | There is no way to: the ABI passes no function pointers in. A test asserts no exported function takes one. | Yes |
| Bounded work per block | A bench test in CI: worst block time for four decks with every effect on must stay under 20% of a 128-frame budget on the CI runner. Tagged like today's Timing tests, run on their own. | Yes |
| Same result on every machine | Maths functions come from the `libm` crate (0.2.16, MIT), not the system library. No fused multiply-add: Rust does not contract by default; a test pins it. Lane order in vector sums is written out. | Yes |
| `unsafe` only where needed | `forbid(unsafe_code)` in `sholto-dsp`; in `sholto-engine` only the `ffi` and `device` modules may use it (a lint config denies it elsewhere). Miri runs on `sholto-dsp` and on the queue code. | Yes |

**Crates, checked on 25 December 2026 with `cargo info`** (licences must suit GPL-3.0-or-later and the separate commercial licence, so only permissive ones ship):

| Crate | Version | Licence | Use | Ships in the app |
|---|---|---|---|---|
| rtrb | 0.4.1 | MIT OR Apache-2.0 | order, event and tap rings | yes |
| libm | 0.2.16 | MIT | maths | yes |
| cc | 1.16.0 | MIT OR Apache-2.0 | compiles miniaudio | build only |
| miniaudio (C, vendored) | 0.11.24 | public domain or MIT-0 | sound card | yes |
| csbindgen | 1.9.8 | MIT | generates the C# declarations | build only |
| assert_no_alloc | 1.1.2 | BSD-1-Clause | allocation check | tests only |
| rtsan-standalone | 0.3.0 | Apache-2.0 | lock and system-call check | tests only |
| proptest | 1.12.0 | MIT OR Apache-2.0 | property tests | tests only |
| libfuzzer-sys | 0.4.13 | (MIT OR Apache-2.0) AND NCSA | fuzzing | tests only |
| hound | 3.5.1 | Apache-2.0 | WAV files in the CLI and tests | CLI only |
| cargo-deny | 0.22.3 | MIT OR Apache-2.0 | fails CI on a disallowed licence | tool |
| cargo-about | 0.9.3 | MIT OR Apache-2.0 | writes the third-party notices | tool |

Considered and not used: the `miniaudio` crate (0.10.0, a wrapper for an older miniaudio); cpal (0.18.2, Apache-2.0; see section 3); `triple_buffer` and `audio_thread_priority` (MPL-2.0: avoidable, so avoided); `no_denormals` (two instructions; not worth a dependency).

`cargo-deny` allows MIT, Apache-2.0, BSD-1/2/3-Clause, Zlib, Unlicense, MIT-0 for anything that ships, and fails on GPL, LGPL, MPL or unknown.

---

## 6. Proof that it sounds and behaves the same

### 6.1 Three levels of comparison

| Level | Applies to | Pass means |
|---|---|---|
| **A, exact** | Stem sum, steady 1x copy, gains, mixing, fades, echo, roll, trans, flanger, reverb, EQ, limiter, key lock (grains are whole-frame copies and its search is plain double arithmetic), seek and loop logic | Every sample bit-identical |
| **B, within 1e-6** | The varispeed sinc read, if the vector sum's lane order cannot be matched (W1-B settles this first) | Largest difference 1e-6 or less (about -120 dB) |
| **C, within 1e-4** | Anything through the maths library: colour filter (`tanh` per sample), filter sweep, crush, trim above centre | Same bound and reasoning as today's `GoldenReference.LibmFilterTolerance` |

A unit that cannot meet its level is a finding to report, not a tolerance to widen quietly.

Positions (playhead after every block) are compared exactly at level A and B: they are double arithmetic with no library calls.

### 6.2 What is compared

1. **Unit vectors.** For each ported unit, the C# class is driven with fixed inputs and its output saved (package W1-X). The Rust unit must reproduce it. These run in any cloud workspace with cargo alone.
2. **Scenario scripts.** A script is a list of engine orders with "render N frames" steps between them, in JSON. It is written at the level of the C ABI, so the same script runs on the C# engine (through the new seam, package W3-X) and on the Rust CLI. The corpus (package W1-B) must cover what today's six scenarios cover plus: stems with mutes and levels, loops (engage, halve, double, resize, wrap crossfade, loop set during a scratch), key lock on and off and across the range edges, seek declick, track-to-stems handover while playing and while paused, end of track forward, reverse into the start, speed clamps, not-a-number inputs, the limiter driven hard, the four-channel cue bus with MASTER CUE and the MIX knob, TRIM and auto gain, every effect's reset fade, two and four decks.
3. **Bench's own measurements.** `scratch`, `latency`, `load-stall` and the gesture scenarios get an `--engine native` switch (package W4-V4). The scratch probe's numbers (mean speed, flutter, largest jump) must match within its existing test limits.
4. **Property tests** (proptest, in Rust): for random valid order sequences, the output is finite, never above the limiter ceiling, the position stays inside the track, and replaying the same sequence gives identical bytes. For random block sizes, rendering in one block equals rendering in many, wherever the C# code has that property.
5. **Fuzzing the boundary** (cargo-fuzz): random order streams including wrong deck numbers, huge and not-a-number values, loads and unloads in every order, buffers released late, a full queue. Must not crash, hang or read a released buffer. A debug build poisons released buffers' ids so a late read is caught.
6. **Long runs under .NET pressure.** A headless host plays four decks with stems on the native engine at a 128-frame block, paced in real time, while a .NET thread runs the allocation loads from the language study. Pass: over 8 hours, zero faults, zero dropped orders, and the Rust thread's longest gap within twice the gap of the same run with no .NET load. The same run on the C# engine is recorded beside it.
7. **Both engines in CI.** The scenario corpus runs on both engines on every pull request into `main` while both exist.

### 6.3 What only the maintainer can judge

On the real FLX4 with the real library, A/B by the setting:
- Scratch, backspin and brake feel; jog nudges; hot cues and cue-play.
- Headphone cue, MASTER CUE and the MIX knob on the four-channel card; master on separate speakers.
- Loops against the other deck with Magnalock; BEAT SYNC; a phrase-timed start.
- Loading tracks and stems on one deck while the other plays.
- A full set, recorded, with the log kept.
- Then the buffer period lowered step by step (10, 5 ms), which is the point of the exercise.

---

## 7. Switching, rollback, removal

- **Setting.** New options class `AudioEngineOptions { Kind = Managed | Native }` in `Sholto.App.Audio`, registered in `SholtoOptions`, default `Managed`, with a test pinning the default. The Host reads `SHOLTO_AUDIO_ENGINE=native` once at start (as it does `SHOLTO_AUDIO_PERIOD_MS`). After the trial, a saved setting and a line in Settings.
- **Selection** happens once, at the composition root (`SholtoStackFactory`): it builds either the SoundFlow playback factory and `AudioEngine`, or the native ones. No code elsewhere knows which.
- **Refusal.** If the library is missing, the version or sizes do not match, or `sh_engine_create` fails, Sholto logs why, tells the DJ once, and starts the C# engine.
- **Fault while playing.** The native engine goes silent and reports. C# offers "restart sound"; it does not silently swap engines mid-set (two different delays would be worse than a clear message).
- **Default stays the C# engine** until the maintainer approves after the trial in wave 5.
- **Rollback** is the setting. For one release after the default changes, both ship.
- **Removal** of the C# engine is its own later change, only after one full release with the native engine as default and no open fault reports: delete the 39 moved files' C# versions, the SoundFlow graph code, and decide on the SoundFlow package (section 3).
- **Changelog.** Nothing user-visible until the setting exists; then one line under New.

---

## 8. Build, packaging, release

- **Layout.** `native/Cargo.toml` (workspace), `native/sholto-dsp`, `native/sholto-engine`, `native/sholto-engine-cli`, `native/probe`, `native/vendor/miniaudio/miniaudio.h`, `native/deny.toml`, `native/about.toml`, `rust-toolchain.toml` (pinned stable). C# side: new project `src/Sholto.App.Audio.Native` (layer `App.*`, references `Sholto.App.Audio`, `Sholto.Data`), added to `Sholto.slnx` and to the architecture tests' layer map.
- **Older Linux.** A library built on the CI image needs that image's C library version or newer, and would fail to load on older systems that .NET itself still runs on. Build with `cargo zigbuild --target x86_64-unknown-linux-gnu.2.31` (cargo-zigbuild, MIT), or in an old-distro container. The floor (2.31 is Ubuntu 20.04 and Debian 11) is the maintainer's call (section 13). A CI step checks the library's highest required symbol version.
- **Processors.** Plain x86-64, no AVX requirement: the Rust code is written as fixed-width lanes the compiler vectorises with what the baseline has. Same reach as today. Checked by running the tests under an emulated baseline CPU in CI.
- **Local builds.** `just native` builds the library and copies `libsholto_engine.so` beside the Host's output. `just run` and `dotnet build` keep working without cargo: with no library present the app uses the C# engine.
- **CI** (`.github/workflows/ci.yml`, which runs before `main` and by hand): add a `native` job (format, clippy with the deny list, tests, cargo-deny, the bindings-are-current check, the symbol-version check) and make `build-and-test` download the built library so the both-engines tests can run. `Swatinem/rust-cache` keeps it short. Estimated added time: a few minutes; to be measured, not promised.
- **Release** (`.github/workflows/release.yml`): one step builds the library with the old-Linux target and puts `libsholto_engine.so` in `dist/` beside `Sholto`. It is not folded into the single file: the archive already holds several files, and a file beside the executable avoids the single-file extraction path. The Host resolves it from `AppContext.BaseDirectory` with a `NativeLibrary` resolver.
- **Installer.** `sholto-setup` installs from the archive; the library is one more file in it. `SetupOptions` and `IRuntimeDependencies` gain nothing: no new system package is needed at run time (miniaudio loads the same system sound libraries as today).
- **Install from source** (`install.sh`): add a Rust toolchain step (rustup, pinned by `rust-toolchain.toml`) and `cargo build --release` before the `dotnet publish` steps; without Rust it warns and builds a Sholto that uses the C# engine.
- **Docs.** `docs/install.md` "What it needs": nothing new at run time; building from source needs Rust (optional, states what is lost without it). `docs/developers.md`: the `native/` layout, how to regenerate bindings, how to run the scenario corpus on both engines. `docs/architecture/audio-engine.md` and its diagram: the engine box becomes two.
- **Notices.** `cargo about generate` writes the Rust crates' licences; a step in the release merges that into `THIRD-PARTY-NOTICES.md`; miniaudio's licence text is added by hand once.
- **Cloud workspaces.** Crates download here (checked). NuGet is blocked here, so in this workspace C# is verified through CI: `gh workflow run ci.yml --ref <branch>` (about 6 minutes). Ordinary cloud builder sessions restore NuGet normally and follow the repository's own rule: the full suite once, at the end, counts in the commit body.

---

## 9. The parallel plan

### 9.1 Dependency graph

```
Wave 0   G0 stop logging (C#)      G1 hardware probe (Rust)
              \                        /
               G2 maintainer measures  ->  GATE (section 2.3)
                              |
Wave 1   W1-A seam (C#)   W1-B scripts   W1-C Rust project   W1-E effect table (C#)   W1-X unit vectors (C#)
            |                 |               |                    |                        |
Wave 2      |            W2-R1 varispeed  W2-R2 key lock  W2-R3 deck source  W2-R4/5/6 effects  W2-R7 bus   W2-D engine plumbing
            |                 \________________________|_______________________________/            |
Wave 3   W3-N3 C# native side <----------------- W3-N1 engine assembly    W3-N2 device       W3-X reference player (C#)   W3-P packaging
            \___________________________________________|__________________/______________________/
Wave 4   W4-V1 same-sound run     W4-V2 property tests and fuzzing     W4-V3 long runs     W4-V4 Bench on the new engine
                              |
Wave 5   W5-T setting and docs  ->  W5-M maintainer trial  ->  default switch  ->  (later) removal
```

**Critical path:** W1-C -> W2-R3 -> W3-N1 -> W4-V1 -> W5-M. The second-longest: W1-A -> W3-N3 -> W4-V3 -> W5-M. Everything else has slack.

**Where more agents do not help.** W1-A (one coherent change to `Deck` and its parts), W3-N1 (assembly), W4-V1 (finding and fixing differences is a single chain of cause and effect), W5-M (one maintainer, one controller).

**Most agents that are useful at once:** wave 0: 2; wave 1: 5; wave 2: 6 (eight packages, but W2-R3 and W2-D need the most integrator attention, and review is the limit); wave 3: 4; wave 4: 4.

### 9.2 Frozen before wave 1: the C# seam

Draft, to live in `src/Sholto.App.Audio/Playback/`. W1-A may refine names during its work; after W1-A merges it is frozen and changes go through the integrator.

```csharp
/// <summary>One deck's sound, as the deck's control code sees it. App thread.</summary>
public interface IDeckPlayback : IDisposable
{
    bool IsLoaded { get; }
    bool IsPlaying { get; }          // what was last asked for, answered at once
    bool HasStems { get; }
    bool CanScratch { get; }
    long PositionSamples { get; }    // a seek asked for but not yet applied is reported as the position
    long LengthSamples { get; }
    void LoadTrack(AudioSamples track);     // takes the caller's reference; released when no longer read
    void SwitchToStems(StemSamples stems);  // handover at the playhead; takes the caller's reference
    void Unload();
    void Play();
    void Pause();
    void Seek(long sample);
    void SetSpeed(float speed);
    void SetKeyLock(bool on);
    void SetLoop(LoopRegion? loop);         // the backend prepares the wrap crossfade itself
    void SetStemGain(int stem, float gain);
    void SetMasterGain(float gain);
    void SetCue(bool on);
    float TakePostFaderPeak();
    void SetEffectParam(string effectId, int paramId, double value);
    void SetEffectTempo(double bpm);
    void SetGrid(double? anchorSec, double beatPeriodSec);
    void ResetEffect(string? effectId);     // null: every effect
    event Action? EndOfTrack;               // raised on the app thread
}

public interface IDeckPlaybackFactory { IDeckPlayback Create(int deckIndex); }

/// <summary>The open sound output, whichever engine is behind it.</summary>
public interface ILiveAudioEngine : IDisposable
{
    MasterRoute Start(string? masterSpeakerName);
    MasterRoute SwitchDevice(string masterSpeakerName);
    void Stop();
    bool IsRunning { get; }
    void SetMasterCue(bool on);
    void SetHeadphoneMix(HeadphoneMixGains gains);
}
```

After W1-A: `Deck`, `DeckMixer`, `TransportControl`, `DeckScratch`, `DeckLooping`, `StemControl` and `TrackLoading` talk to `IDeckPlayback` only. Today's SoundFlow code sits behind it as `SoundFlowDeckPlayback`. `IEngineDeck`, `IMixSource.Component` and `ITrackLoading.AttachEngine` leave the public ports and become internal to the SoundFlow side. `IAudioEngineFactory` returns `ILiveAudioEngine`.

### 9.3 Frozen before wave 2

Set by wave 1, then frozen:
- **Rust signatures** in `sholto-dsp` (W1-C writes them as empty modules, one file per wave-2 unit, so no wave-2 package edits a shared file):
  ```rust
  pub trait GrainSource { fn frame_count(&self) -> usize; fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]); }
  pub trait Stretcher  { fn reset(&mut self);
                         fn render(&mut self, src: &mut dyn GrainSource, out: &mut [f32], position_frames: &mut f64, start_speed: f32, end_speed: f32) -> usize; }
  pub trait Effect     { fn process(&mut self, buf: &mut [f32], channels: usize); fn reset_state(&mut self); fn skip_at_mix_zero(&self) -> bool; }
  pub fn sinc_read(kernel: &SincKernel, work: &mut SincWork, src: &mut dyn GrainSource, out: &mut [f32], max_frames: usize,
                   start_speed: f32, end_speed: f32, ramp_offset: usize, ramp_frames: usize,
                   src_frame: &mut f64, boundary_frame: f64, max_src_frame: i64) -> usize;
  ```
  Every unit takes its working memory as slices handed in at construction (no allocator exists in this crate).
- **The scenario script format** (W1-B) and **the unit vector format** (W1-X).
- **The comparison levels** of section 6.1, with the lane-order finding from W1-B.

### 9.4 Frozen before wave 3

- **The C ABI** (W2-D): `native/sholto-engine/src/abi.rs` and the generated `NativeMethods.g.cs`. After this, any change bumps `SH_ABI_VERSION` and goes through the integrator.
- **The engine crate's module list** (`lib.rs`, owned by W2-D).

### 9.5 Who integrates, and how conflicts are handled

- **One integrator** (a desktop agent, top model) owns the branch `feat/rust-engine`, cut from `develop`. The plan and its logs live there under `docs/plans/rust-engine/` and are removed before that branch merges into `develop`, as the repository's rules require.
- **Where work lands.**
  - C#-only packages that are useful without Rust and change no behaviour land on `develop` by the normal flow: G0, W1-A, W1-B's characterisation tests, W1-E, W1-X. The integrator merges `develop` into `feat/rust-engine` after each.
  - Everything that needs cargo lands on `feat/rust-engine` only, so `develop` stays releasable by the existing release flow until the trial.
  - `feat/rust-engine` merges into `develop` after wave 4 passes and before the trial release candidate.
- **File ownership is the conflict rule.** Each package lists the files it owns. No two packages in a wave own the same file. Shared files (`SholtoOptions.cs`, `SholtoStackFactory.cs`, `Sholto.slnx`, `BenchCli.cs`, `ci.yml`, `CHANGELOG.md`, `justfile`, `native/sholto-dsp/src/lib.rs`) have exactly one owner per wave, named below; anyone else asks the integrator for the one line they need.
- **Order inside wave 1.** W1-X's export tool merges to `develop` and its vectors are produced **before** W1-A merges, then produced again after. The two sets must be byte-identical; the integrator checks. This is the only cover for stems, loops and key lock while the seam goes in, because today's goldens do not reach them. W1-E merges before W1-X's final export, since the export includes the effect table.
- **Packages that can start early.** W3-X needs only W1-A and W1-B, so it can run during wave 2; W3-N1 uses its references. W3-N3 can start against a fake native layer as soon as W2-D freezes the ABI. W3-P's CI step that hands the built library to the .NET tests must merge before W3-N3's real-library tests can pass.
- **A package that finds it needs a frozen interface changed stops and reports.** The integrator decides, bumps the version, and tells every package that depends on it.
- **Each package ends with acceptance checks another agent can run.** The integrator runs them before merging.

### 9.6 Standing rules (paste under every brief)

```
Standing rules for this job (Sholto, repository freedomfirst26/sholto):
- Never write any person's name anywhere: code, comments, tests, docs, commit messages, branch names. Say "the maintainer" or "the DJ".
- No co-author trailer on commits.
- Touch only the files your brief says you own. If you need a change elsewhere, stop and report it; do not make it.
- Do not change a frozen interface (docs/plans/rust-engine/frozen/). Report what you need instead.
- C#: no statics except where the language or a framework forces them; collaborators through constructors; primary
  constructors storing into _fields; one type per file; tunable values in an options class registered in SholtoOptions,
  with a test pinning its defaults; interfaces for collaborators only. Layers: Interface.* -> Data only; App.* -> Data and
  App.*; the architecture tests enforce it.
- Rust: stable toolchain pinned by rust-toolchain.toml; `cargo fmt`, `cargo clippy` with the workspace deny list, `cargo test`
  and `cargo deny check` must pass; no new crate without the integrator's yes; sholto-dsp is no_std with no allocator and
  forbids unsafe.
- If the graphify tools (query_graph and friends) are available, call query_graph before the first grep or file read.
- Run the full test suite once, at the end, and put pass/fail counts in the commit body. Where NuGet is blocked, run
  `gh workflow run ci.yml --ref <your branch>` and wait for it instead.
- No CHANGELOG line unless your brief says so: nothing here is visible to a DJ yet.
- Plans and logs live only on feat/rust-engine under docs/plans/rust-engine/. Read them with
  `git show origin/feat/rust-engine:docs/plans/rust-engine/<file>`.
- Finish by pushing your branch and reporting: what you did, the acceptance checks' results, and anything you could not do.
```

### 9.7 Work packages

Sizes are relative: S (one sitting), M (several), L (the big ones). "Top" means the most capable model at high effort; "Standard" a mid-tier model at medium effort.

---

#### Wave 0

**G0. Log the longest stop** · C# · S · Standard · lands on `develop`
- **Goal:** the `[AudioTiming]` line and the system report show the longest single runtime stop in the interval, and how many were garbage collection and how many were not.
- **Owns:** `src/Sholto.App.Audio/Timing/RuntimeStopWatcher.cs` (new), `IRuntimeStopWatcher.cs` (new), `RuntimeStops.cs` (new record), `AudioTimingReporter.cs`, `tests/Sholto.App.Audio.Tests/Timing/RuntimeStopWatcherTests.cs` (new), the reporter's existing test file, the one factory or composition file that constructs the reporter (one added constructor argument; I did not trace which file that is, so the agent finds it and names it in its report), the paragraph "Callback timing" in `docs/developers.md`.
- **Inputs:** none. **Relies on:** nothing frozen.
- **Steps:** an `EventListener` on the runtime's own event source for suspend-begin and restart-end events; keep the longest stop and the two counts, reset each report; add them to `Format`. The listener must never run on the sound thread and must not allocate per event beyond what the runtime forces.
- **Tests:** a forced `GC.Collect()` produces a stop above zero; the line's shape is pinned; with timing off nothing is created.
- **Acceptance:** full suite green; `dotnet run --project tools/Sholto.Interface.Bench -- load-stall` shows no more late callbacks than before.
- **Risks:** the listener itself adds load. Measure with load-stall and say so.

> **Brief G0.** In Sholto (.NET 10 DJ app), `src/Sholto.App.Audio/Timing/AudioTimingReporter.cs` logs one line a minute with the garbage collector's total pause. Add the longest single runtime stop in that interval, and counts of stops caused by garbage collection and by anything else (the run-time compiler also stops threads). Use a `System.Diagnostics.Tracing.EventListener` on the `Microsoft-Windows-DotNETRuntime` source, pairing its suspend-begin and restart-end events. Put it behind `IRuntimeStopWatcher` (new file, one type per file), built once and injected into the reporter. It must not run on the sound thread. Add tests: a forced collection yields a stop above zero; the log line's exact shape; nothing is created when `AudioTimingOptions.Enabled` is false. Update the "Callback timing" paragraph in `docs/developers.md`. You own only the files named in the plan for G0. Prove you added no late callbacks with `dotnet run --project tools/Sholto.Interface.Bench -- load-stall`, before and after.

**G1. Hardware probe** · Rust · S · Standard · lands on `feat/rust-engine`
- **Goal:** one small program the maintainer runs to learn whether his PC can hold a small buffer with no .NET at all.
- **Owns:** `native/Cargo.toml` (workspace root, `probe` only for now), `native/probe/**`, `native/vendor/miniaudio/**` (miniaudio 0.11.24, one header, with its licence file), the `native-probe` job of `.github/workflows/ci.yml` (new, manual trigger, uploads the binary).
- **Steps:** open the default device, or the first device whose name contains a given text, through miniaudio's PulseAudio backend as float 48 kHz, 2 or 4 channels, period `--period-ms`, 3 periods; play silence for `--minutes`; in the callback record the gap between callbacks into fixed buckets; print callbacks, late count (gap over 3 periods), p50, p99, max gap; ask rtkit for real-time priority from the main thread using the callback's thread id (`busctl`, as `RtkitRealtimeKit.cs` does) and print what it got.
- **Tests:** histogram maths; argument parsing. The device path is tested by hand.
- **Acceptance:** `cargo build --release` gives one binary; `./sholto-rt-probe --period-ms 20 --minutes 0.1` runs on a machine with PulseAudio or PipeWire and prints a summary; the workflow uploads a binary built for glibc 2.31.
- **Risks:** none to the app; it is a separate program.

> **Brief G1.** Write a small Rust command-line program, `sholto-rt-probe`, in `native/probe/` of the Sholto repository (create `native/Cargo.toml` as a workspace with this one member). It measures whether a Linux PC can run a sound callback at a small buffer. Vendor miniaudio 0.11.24 (single header, public domain or MIT-0) under `native/vendor/miniaudio/` and compile it with the `cc` crate; write the few FFI declarations you need by hand. Options: `--period-ms N` (default 5), `--minutes M` (default 30), `--device TEXT` (first playback device whose name contains it; default device otherwise), `--channels 2|4`. Open the device as 32-bit float, 48 kHz, 3 periods, PulseAudio backend first. The callback writes silence and records the time since the previous callback into a fixed array of 0.25 ms buckets (no allocation, no locks, no printing in the callback). From the main thread, ask RealtimeKit for SCHED_RR 20 for the callback thread with `busctl --system call org.freedesktop.RealtimeKit1 /org/freedesktop/RealtimeKit1 org.freedesktop.RealtimeKit1 MakeThreadRealtimeWithPID ttu <pid> <tid> 20` and print whether it worked. At the end print: callbacks, late wake-ups (gap over 3 periods), gap p50, p99, max in ms. Add the `native-probe` job of `.github/workflows/ci.yml`, manual trigger only, that builds for `x86_64-unknown-linux-gnu.2.31` with cargo-zigbuild and uploads the binary. Unit-test the bucket maths and the argument parsing.

**G2. The maintainer's measurements** · section 2.2 · decides the gate.

---

#### Wave 1

**W1-A. The engine seam** · C# · L · Top · lands on `develop`
- **Goal:** deck control code talks to `IDeckPlayback`; the app talks to `ILiveAudioEngine`; SoundFlow types leave the ports. No change in sound or behaviour.
- **Owns:** in `src/Sholto.App.Audio/`: `Playback/**` (new), `Decks/Deck.cs`, `DeckMixer.cs`, `DeckFactory.cs`, `DeckLooping.cs`, `TransportControl.cs`, `IEngineDeck.cs`, `Scratching/DeckScratch.cs`, `DeckScratchFactory.cs`, `IDeckScratchFactory.cs`, `Loading/TrackLoading.cs`, `ITrackLoading.cs`, `Stems/StemControl.cs`, `Mixing/IMixSource.cs`, `AudioEngine.cs`, `INeedsAudioEngine.cs`, `Decoding/PlaybackProviderFactory.cs`, `IPlaybackProviderFactory.cs`. In `src/Sholto.App/`: `AudioEngineFactory.cs`, `IAudioEngineFactory.cs`, `Lifecycle/AudioOutput.cs`, `Lifecycle/AppLifecycleFactory.cs`, `Mixer/MasterCueOutput.cs`, `Mixer/IMasterCueEngineSink.cs`. In `src/Sholto.Host/`: `SholtoStackFactory.cs`. In `tools/Sholto.Interface.Bench/`: `Rendering/BenchDeck.cs`, `BenchDeckFactory.cs`, `OfflineRenderer.cs`, `RenderSession.cs`. Tests that construct these types.
- **Relies on:** section 9.2.
- **Steps:** introduce the interfaces; move today's SoundFlow player, provider, handover and mixer wiring behind `SoundFlowDeckPlayback`; make `DeckLooping` call `SetLoop` (the tail is built inside the playback); make `DeckMixer` send effect values through `SetEffectParam`, `SetEffectTempo`, `SetGrid`; keep `LoadStreaming` on the SoundFlow side only; make `AudioEngine` implement `ILiveAudioEngine`.
- **Tests:** the existing suite; a new test that `Deck` compiles against a fake `IDeckPlayback` and drives it as expected for play, seek, scratch start and end, loop, stem switch.
- **Acceptance:** all six golden renders bit-identical with **no** fixture regenerated; `git diff` shows no change under `tests/Sholto.App.Audio.Golden/Fixtures`; the architecture tests pass; `grep -rn "using SoundFlow" src/Sholto.App src/Sholto.Host` finds nothing (the composition root may still name Sholto's own `SoundFlowDeckPlayback` factory); W1-X's vectors exported before and after are byte-identical (section 9.5).
- **Risks:** highest of wave 1. `Deck`'s parts are wired with delegates that close over the SoundFlow player; order of calls on load and on scratch release matters (see the comment in `DeckScratch.EndScratch`).

> **Brief W1-A.** Sholto's deck code (`src/Sholto.App.Audio/Decks/Deck.cs` and the parts it builds: `DeckMixer`, `TransportControl`, `DeckLooping`, `StemControl`, `Scratching/DeckScratch`, `Loading/TrackLoading`) is wired directly to SoundFlow's `SoundPlayer`, `Mixer` and to `ScratchDataProvider` / `StemMixDataProvider`. Put one seam between the control code and the sound: the interfaces `IDeckPlayback`, `IDeckPlaybackFactory` and `ILiveAudioEngine` given in `docs/plans/rust-engine/frozen/csharp-seam.md`. Move today's SoundFlow code behind an implementation named `SoundFlowDeckPlayback` without changing what it does. After your change, none of the control classes may mention a SoundFlow type, `IEngineDeck.AttachEngine`, `IMixSource.Component` and `ITrackLoading.AttachEngine` are internal to the SoundFlow side, `Sholto.App` and `Sholto.Host` use no SoundFlow namespace (the composition root may name your own SoundFlow-backed factory), and `IAudioEngineFactory` returns `ILiveAudioEngine`. Keep `LoadStreaming` working for Bench on the SoundFlow side. This must not change a single sample: the six golden tests in `tests/Sholto.App.Audio.Golden` must pass with their fixtures untouched. Read `DeckScratch.EndScratch`, `TrackLoading.SwitchToStemMode` and `HandoverFeed` closely before you start: the order of calls there is deliberate. Add a test that drives `Deck` against a recording fake of `IDeckPlayback`. You own only the files listed for W1-A in the plan.

**W1-B. Scenario scripts and what .NET really does** · C# and JSON · M · Top · scripts on `feat/rust-engine`, tests on `develop`
- **Goal:** the script format; the corpus of scenarios; and the facts about .NET arithmetic that decide whether Rust can match bit for bit.
- **Owns:** `tests/golden-corpus/scripts/**` and `tests/golden-corpus/README.md` (new), `tests/Sholto.App.Audio.Tests/Characterisation/**` (new), `docs/plans/rust-engine/frozen/script-format.md`, `docs/plans/rust-engine/findings/dotnet-arithmetic.md`.
- **Steps:** define the JSON script (orders named as in the C ABI, `render` steps in frames, signal generators by name and seed so no audio files are committed); write one script per case in section 6.2 item 2; write tests that pin: the order in which `Vector256.Sum` and `Vector.Dot` add their lanes, on a machine with and without AVX2; that no fused multiply-add happens in the reader; the exact results of `MathF.Tanh`, `Tan`, `Exp`, `Log`, `Pow` over a table of inputs.
- **Acceptance:** every script validates against the schema (a small validator test); the characterisation tests pass on CI; the findings file states the lane order in one sentence and says whether level A is reachable for the sinc read.
- **Risks:** low.

> **Brief W1-B.** Sholto will get a second sound engine that must produce the same output as today's C# one. Define how the two are compared. (1) Design a small JSON "scenario script": a list of steps, each either an engine order (load a generated track onto a deck, switch to generated stems, play, pause, seek, set speed, key lock, loop on or off with sample bounds, stem gain, master gain, cue, effect parameter by id, effect tempo, grid, effect reset, master cue, headphone mix) or `render N frames`. Tracks and stems are named generators with a seed (tone stacks, noise, clicks at a tempo), never audio files. Write the format to `docs/plans/rust-engine/frozen/script-format.md` and a schema plus a validator test. (2) Write the corpus under `tests/golden-corpus/scripts/`: every case listed in section 6.2 item 2 of the plan, one file each, short (seconds). (3) In `tests/Sholto.App.Audio.Tests/Characterisation/`, pin what .NET's arithmetic does, because a Rust port must copy it: the lane order of `Vector256.Sum(Vector256<float>)` and of `Vector.Dot`, the absence of fused multiply-add in `PolyphaseSincReader`, and a table of `MathF.Tanh/Tan/Exp/Log/Pow` results. Write what you find, in plain sentences, to `docs/plans/rust-engine/findings/dotnet-arithmetic.md`. You own only the files listed for W1-B.

**W1-C. The Rust project, its rules and CI** · Rust · M · Top · `feat/rust-engine`
- **Goal:** a workspace where breaking a real-time rule fails the build or the tests, with every wave-2 module present as an empty file.
- **Owns:** `native/**` except `probe/` and `vendor/`, `rust-toolchain.toml`, `.github/workflows/ci.yml` (adds the `native` job), `justfile`, `.gitignore`, `docs/plans/rust-engine/frozen/rust-signatures.md`, `native/README.md`.
- **Steps:** crates `sholto-dsp` (`no_std`, no alloc, `forbid(unsafe_code)`, the clippy deny list), `sholto-engine` (cdylib and rlib), `sholto-engine-cli`; the traits of section 9.3; one empty module file per wave-2 unit with its public signatures and `todo!()`-free stubs that compile; `assert_no_alloc` test harness; `deny.toml`; `about.toml`; the CI job; `just native`, `just native-test`.
- **Tests:** a test that allocating inside the harness aborts; a test that the `no_std` crate builds for a target with no `std`.
- **Acceptance:** `cargo fmt --check`, `cargo clippy -- -D warnings`, `cargo test`, `cargo deny check` pass; adding `Vec::new()` to `sholto-dsp` fails to compile (shown in the README as a transcript).
- **Risks:** low.

> **Brief W1-C.** Set up the Rust side of Sholto under `native/` (a workspace root already exists with one member, `probe`; extend it). Create three crates. `sholto-dsp`: `#![no_std]`, no `alloc`, `#![forbid(unsafe_code)]`, maths through the `libm` crate; it will hold all per-sample sound code. `sholto-engine`: a `cdylib` plus `rlib` that will hold the engine and a C ABI. `sholto-engine-cli`: a binary that will play scenario scripts to WAV files. In `sholto-dsp`, write the traits and function signatures from `docs/plans/rust-engine/frozen/rust-signatures.md`, and create one module file for each unit that later jobs will fill (`resample`, `grain`, `stretch`, `source`, `fx::{stage, trim, eq, color_filter, echo, roll, crush, trans, reverb, flanger, sweep}`, `bus::{limiter, mix, meter}`, `timing`), each compiling, each with its public signatures, so those jobs never edit `lib.rs` or `mod.rs`. Workspace lints: deny `clippy::indexing_slicing`, `unwrap_used`, `expect_used`, `panic` in `sholto-dsp`. Add a test harness using `assert_no_alloc` that aborts if a closure allocates, `deny.toml` allowing only MIT, Apache-2.0, BSD, Zlib, Unlicense and MIT-0, and a `native` job in `.github/workflows/ci.yml` running format, clippy, tests and `cargo deny check` with a cargo cache. Add `just native` and `just native-test`. Document in `native/README.md` how each real-time rule is enforced. You own only the files listed for W1-C.

**W1-E. Effect table** · C# · S · Standard · lands on `develop`
- **Goal:** one table of effect ids, parameter ids, ranges and defaults that does not need an effect object to exist.
- **Owns:** `src/Sholto.App.Audio/Effects/DeckEffectCatalog.cs`, `IDeckEffectCatalog.cs`, `DeckEffectCatalogEntry.cs` (new); `tests/Sholto.App.Audio.Tests/Effects/DeckEffectCatalogTests.cs` (new); `tests/golden-corpus/effect-catalog.json` (new: the table as JSON, for the Rust tests).
- **Acceptance:** a test builds the real chain with `DeckEffectFactory` and asserts the catalogue equals every effect's `EffectId` and `Params`, in chain order; the same test fails if `effect-catalog.json` differs from the catalogue (regenerated only with `SHOLTO_GOLDEN_REGEN=1`).

> **Brief W1-E.** In Sholto, each deck effect class (`src/Sholto.App.Audio/Effects/*.cs`, `Mixing/BiquadEq3Band.cs`, `Mixing/DjFilter.cs`) carries its own parameter table (`DeckEffect.Params`). A second sound engine will need the same table without building those objects. Add `DeckEffectCatalog` (behind `IDeckEffectCatalog`, built by a factory instance, no statics): for the deck chain in `DeckEffectFactory.DeckChain` order, each effect's id and its parameters (id, name, min, max, default, curve). Do not edit the effect classes. Add a test that builds the real chain and asserts the catalogue matches it exactly, so the two cannot drift. Also write the table to `tests/golden-corpus/effect-catalog.json` (the test writes it when `SHOLTO_GOLDEN_REGEN=1` is set and otherwise fails if the file differs); a Rust test will read that file. You own only the three new source files, the one new test file and that JSON file.

**W1-X. Unit vectors from the C# engine** · C# · M · Standard · tool on `develop`, vectors on `feat/rust-engine`
- **Goal:** for every unit that will be ported, input and expected output files a Rust test can read.
- **Owns:** `tools/Sholto.Interface.Bench/Vectors/**` (new), `tools/Sholto.Interface.Bench/BenchCli.cs` and `Program.cs` (this wave), `tests/golden-corpus/vectors/**`, `docs/plans/rust-engine/frozen/vector-format.md`, `tests/Sholto.Interface.Bench.Tests/Vectors/**` (new).
- **Steps:** a Bench command `export-vectors --out <dir>` that drives, with fixed seeds: `SincKernel` tables; `PolyphaseSincReader.Read` over a speed and position matrix including reverse, ramps, 8x, off both ends; `KeyLockStretcher.Render`; both grain sources including loop seams; `ScratchDataProvider` and `StemMixDataProvider` `ReadBytes` over scripted seeks, speeds, loops and handover; every effect's `Process` over scripted parameter changes and resets; `PeakLimiter`; `CueOutputRouter.MixDeckInto` and `Render` for 2 and 4 channels. Format: little-endian float32 raw files plus one JSON index per unit.
- **Acceptance:** the command is deterministic (two runs, identical bytes; a test asserts it); the vectors are produced by a CI run and committed; total size under 30 MB.

> **Brief W1-X.** Sholto's sound code will be ported from C# to Rust unit by unit, and each Rust unit must reproduce the C# unit's output. Add a command to the developer tool `tools/Sholto.Interface.Bench`: `export-vectors --out <dir>`. For each unit listed for W1-X in the plan, drive the real C# class with fixed, seeded inputs and write the inputs, the parameters and the outputs: raw little-endian float32 files plus one JSON index per unit (describe the format in `docs/plans/rust-engine/frozen/vector-format.md`). Bench already has access to the audio project's internals. Cover edge cases on purpose: reverse reads past the start, flings off the end, speed ramps, speed 0, 8x, not-a-number speed, loop seams and wraps inside one buffer, seeks between buffers, stem gains at 0 and 1, every effect switched on and off mid-buffer, reset fades, 2 and 4 channel mixing. Two runs must give identical bytes; add a test for that. Keep the whole set under 30 MB. Run it in CI (`gh workflow run ci.yml --ref <branch>` builds; add a manual job step or run it where NuGet works), download the output and commit it under tests/golden-corpus/vectors/. You own only the files listed for W1-X.

---

#### Wave 2

All wave-2 Rust packages share this shape: **Inputs:** the C# source named, the unit's vectors, `findings/dotnet-arithmetic.md`. **Relies on:** `frozen/rust-signatures.md`, `frozen/vector-format.md`. **Tests to write:** one test per vector file at the unit's comparison level; unit tests for each branch the vectors do not reach; a no-allocation test through the harness. **Acceptance:** `cargo test -p sholto-dsp <module>` green; clippy clean with the deny list; a short `PORT-NOTES.md` section listing every place the Rust differs in structure from the C# and why. All run in a cloud workspace with cargo only. **Lands on** `feat/rust-engine`.

| Id | Unit | C# source (lines) | Owns in `native/sholto-dsp/src/` | Level | Size | Model |
|---|---|---|---|---|---|---|
| W2-R1 | Varispeed and grain sources | `Resampling/PolyphaseSincReader.cs` (271), `SincKernel.cs` (91), `TimeStretch/StereoBufferGrainSource.cs` (34), `StemMixGrainSource.cs` (162) | `resample/**`, `grain/**` | A if W1-B allows, else B | M | Top |
| W2-R2 | Key lock | `TimeStretch/KeyLockStretcher.cs` (229) | `stretch/**` | A | M | Standard |
| W2-R3 | Deck source | `Scratching/ScratchDataProvider.cs` (281), `Stems/StemMixDataProvider.cs` (544), `StemFadeIn.cs`, `StemLoopCrossfade.cs`, `StemLoopTail.cs`, `StemLoopBounds.cs` (165), `Output/HandoverFeed.cs` (77) | `source/**` | A (B on the sinc path) | L | Top |
| W2-R4 | Effects: stage, trim, EQ, colour filter | `Effects/EffectOutputStage.cs` (143), `TrimEffect.cs` (120), `Mixing/BiquadEq3Band.cs` (271), `DjFilter.cs` (241), `Sholto.App.Dsp/SmoothingExtensions.cs`, `DenormalExtensions.cs` | `fx/stage.rs`, `trim.rs`, `eq.rs`, `color_filter.rs`, `smooth.rs` | A; C for filter and trim above centre | M | Standard |
| W2-R5 | Effects: echo, roll, crush, trans | `Effects/EchoEffect.cs` (159), `BeatRepeatEffect.cs` (172), `CrushEffect.cs` (155), `TransEffect.cs` (170), `BeatSyncedEffect.cs` (85), `Tempo/TempoMath.cs` (29) | `fx/echo.rs`, `roll.rs`, `crush.rs`, `trans.rs`, `tempo.rs` | A; C for crush | M | Standard |
| W2-R6 | Effects: reverb, flanger, filter sweep | `Effects/ReverbEffect.cs` (165), `FlangerEffect.cs` (137), `FilterSweepEffect.cs` (148) | `fx/reverb.rs`, `flanger.rs`, `sweep.rs` | A; C for sweep | M | Standard |
| W2-R7 | Bus, meter, timing | `Mixing/PeakLimiter.cs` (144), `Output/CueOutputRouter.cs` (269, the maths), `Timing/CallbackTimingHistogram.cs` (42), `CallbackTimingRecorder.cs` (59) | `bus/**`, `timing/**` | A | M | Standard |

Notes that go in the briefs:
- **R1:** the eight-lane accumulators are written as `[f32; 8]` with the reduction order W1-B found. The stretched path's table reads stay checked; an out-of-range index must weigh zero, as the C# does. Never throws: wrong speed or position gives silence and leaves the position alone.
- **R2:** the search uses `f64` sums exactly as written; do not reorder them.
- **R3:** the hardest port. One writer of position; a seek is taken once at the top of a buffer; a reported position prefers the pending seek (the engine exposes `applied_seq` instead, see 4.1). Keep: steady 1x snaps to a frame and copies; the chunked loop so one buffer survives several wraps; the wrap subtracts the period rather than snapping; the crossfade is armed only when idle; carry-into-loop; the handover continues from the last output frame; reverse past the start is silence pinned at zero and never a short read. The loop tail comes from a fixed pool of four tails, not an allocation.
- **R4 to R6:** each effect has two halves in one file: `apply` (what a parameter or tempo change does, run on the caller's thread, may use `libm`) and `process` (per buffer). The parameter ids and ranges must equal W1-E's catalogue; a test reads `tests/golden-corpus/effect-catalog.json` and checks.
- **R7:** the limiter's running sum is re-summed once per buffer, as the C# does; the peak meter is max of absolute values times gain times headroom, before the limiter.

> **Brief W2-Rn (template; fill the unit's row).** You are porting one unit of Sholto's sound code from C# to Rust. The C# is the specification: read every line of `<C# source files>` in `src/Sholto.App.Audio` (and `src/Sholto.App.Dsp` where named), including comments, which record why edge cases are handled as they are. Write the Rust in `native/sholto-dsp/src/<owned paths>` against the signatures already there (do not change them; `docs/plans/rust-engine/frozen/rust-signatures.md`). The crate is `no_std` with no allocator and forbids `unsafe`: working memory arrives as slices at construction; maths functions come from the `libm` crate; indexing must be checked (`get`, iterators, or chunked slices) because the lints deny plain indexing. Keep the C#'s order of floating-point operations exactly: no reordering, no fused multiply-add, and the lane order described in `docs/plans/rust-engine/findings/dotnet-arithmetic.md`. Your tests read the unit's vectors from `tests/golden-corpus/vectors/<unit>/` (format: `docs/plans/rust-engine/frozen/vector-format.md`) and must match at level `<A|B|C>`: A is bit-identical; B is within 1e-6; C is within 1e-4. If you cannot reach the level, do not widen it: report the first differing sample and what you think causes it. Also test every branch the vectors miss, and add one test through the no-allocation harness. Write a `PORT-NOTES.md` section for your unit. Notes for this unit: `<notes>`.

**W2-D. Engine plumbing and the C ABI** · Rust · M · Top · `feat/rust-engine`
- **Goal:** the ABI of section 4.2 as real declarations, the order queue, the state block, the event queue, the panic guard, and the generated C# file.
- **Owns:** `native/sholto-engine/src/lib.rs`, `abi.rs`, `queue.rs`, `state.rs`, `events.rs`, `fault.rs`, `build.rs`, `native/sholto-engine/tests/abi_*.rs`, `src/Sholto.App.Audio.Native/NativeMethods.g.cs`, `docs/plans/rust-engine/frozen/abi.md`.
- **Steps:** declare every function and struct; implement create, destroy, state pointers, the queues (rtrb), sequence numbers, `sh_abi_sizes`, `catch_unwind` wrappers, last-error text; functions whose engine logic arrives in wave 3 enqueue their order and return; csbindgen in `build.rs`; a compile-time check that each atomic state struct has the size and offsets of its plain mirror; `lib.rs` declares the wave-3 modules (`deck`, `chain`, `engine`, `render`, `control`, `device`) as empty files.
- **Tests:** orders come out in order with their sequence numbers; a full queue returns the error and drops nothing already queued; a panic inside an exported function returns `SH_ERR_PANIC`; no exported function takes a function pointer; the generated file is current.
- **Acceptance:** `cargo test -p sholto-engine` green; `git diff --exit-code` after a rebuild shows the generated file unchanged; `frozen/abi.md` lists every function with its ownership rule.

> **Brief W2-D.** Implement the boundary of Sholto's Rust sound engine in `native/sholto-engine`. The draft C ABI is in section 4.2 of `docs/plans/rust-engine/plan.md`: implement its declarations exactly, then freeze them in `docs/plans/rust-engine/frozen/abi.md` with one ownership sentence per function. Build: an order queue (single reader, the sound thread; use `rtrb`), where every order is a fixed-size plain struct with a sequence number; a per-deck and a per-engine state block of 8-byte fields that the sound thread writes atomically and the host reads straight from memory; an event queue going out; `sh_abi_version` and `sh_abi_sizes`; a last-error string per calling thread. Wrap every exported function in `catch_unwind`: a panic returns `SH_ERR_PANIC` and never crosses the boundary. No exported function may take a function pointer: Rust never calls the host. Generate the C# declarations with `csbindgen` in `build.rs` into `src/Sholto.App.Audio.Native/NativeMethods.g.cs` and commit that file; csbindgen does not understand Rust's atomic types, so declare the state structs with plain `u64` fields for the generator and assert at compile time that the atomic versions have the same size and field offsets. Orders whose engine logic does not exist yet just enqueue. Declare the later modules (`deck`, `chain`, `engine`, `render`, `control`, `device`) as empty files so later jobs never edit `lib.rs`. Tests: ordering and sequence numbers; a full queue; a forced panic; "no function pointers in the ABI"; the generated file is up to date. You own only the files listed for W2-D.

---

#### Wave 3

**W3-N1. Engine assembly and the script player** · Rust · L · Top · `feat/rust-engine`
- **Goal:** a whole engine with no sound card: decks, the effect chain in deck order, the bus, order application, `sh_render`, and a CLI that plays scenario scripts to WAV.
- **Owns:** `native/sholto-engine/src/deck.rs`, `chain.rs`, `engine.rs`, `render.rs`, `control/**`; `native/sholto-engine-cli/**`; `native/sholto-engine/tests/engine_*.rs`.
- **Inputs:** every wave-2 unit; `frozen/abi.md`; `frozen/script-format.md`; the C# files it replaces: `Loading/TrackLoading.cs` (the player and handover wiring), `Decks/TransportControl.cs`, `Scratching/DeckScratch.cs`, `Effects/DeckEffectFactory.cs` (chain order), `Output/CueOutputRouter.cs`, and SoundFlow's `SoundPlayer` behaviour as observed through W1-X's provider vectors.
- **Steps:** the deck's play state (playing, paused, ended) and what each state renders; apply orders at the top of the buffer; chain order TRIM, EQ, echo, roll, crush, trans, reverb, flanger, filter sweep, colour filter; bus mix, headroom, limiters, tap ring, peaks, stamp, histograms; release events for buffers; all working memory allocated in `sh_engine_create` from the config.
- **Tests:** engine-level tests for each order; block-size independence where the C# has it; the no-allocation harness around `sh_render`; the six existing golden scenarios re-expressed as scripts match the C# fixtures already in the repository.
- **Acceptance:** `sholto-engine-cli play <script> --out x.wav` works for every script in the corpus; the six legacy scenarios pass at their levels against `tests/Sholto.App.Audio.Golden/Fixtures`.
- **Risks:** what SoundFlow's player does at the edges (pause mid-buffer, end of stream, seek while paused) is not written in Sholto's source. W3-X's reference renders are the arbiter; expect a round of fixes in W4-V1.

> **Brief W3-N1.** Assemble Sholto's Rust sound engine from finished parts. `native/sholto-dsp` holds the ported units (sources, key lock, effects, limiter, mixing); `native/sholto-engine` has the C ABI, an order queue and state blocks. Write the middle: `deck.rs` (one deck: its source, play state, effect chain), `chain.rs` (the effects in this order: trim, EQ, echo, roll, crush, trans, reverb, flanger, filter sweep, colour filter; each wrapped by the output stage), `engine.rs` and `render.rs` (apply queued orders at the top of each buffer, render every deck, mix master and headphone buses with the headroom gain, run one limiter per bus, feed the recording ring, publish positions, peaks, the stamp and timing), `control/` (what each exported order does on the caller's thread before it is queued). All memory is allocated in `sh_engine_create`; `sh_render` and everything under it must not allocate, lock, block or panic, and a test must prove the first. The C# it replaces is the specification: read `src/Sholto.App.Audio/Output/CueOutputRouter.cs`, `Loading/TrackLoading.cs`, `Decks/TransportControl.cs`, `Scratching/DeckScratch.cs`, `Output/HandoverFeed.cs` and `Effects/DeckEffectFactory.cs` in full. Then write `sholto-engine-cli`: `play <script.json> --out <wav>` runs a scenario script (format in `docs/plans/rust-engine/frozen/script-format.md`) through `sh_render` with a fixed block size, and `compare a.wav b.wav --tolerance X` reports the first and the largest difference. Re-express the six scenarios in `tests/Sholto.App.Audio.Golden/Scenarios.cs` as scripts and make them match the fixtures in that folder (bit-identical, except the filter within 1e-4). You own only the files listed for W3-N1.

**W3-N2. The sound card** · Rust · M · Top · `feat/rust-engine`
- **Goal:** open, run, stop and list devices through miniaudio from Rust, calling the engine's render from the device thread.
- **Owns:** `native/sholto-engine/src/device/**`, `native/sholto-engine/tests/device_*.rs`.
- **Inputs:** `AudioEngine.cs` (how the device is configured), `ControllerChannelLinks.cs` (the channel order relied on), G1's probe (the FFI already written).
- **Steps:** context and device setup equal to SoundFlow's for the same format, channels, period and period count; the callback wrapper: set flush-to-zero and denormals-are-zero, publish the thread id on the first call, `catch_unwind`, on a fault write silence and set the flag; device-lost event; `sh_devices_list` with the same names miniaudio gives SoundFlow.
- **Tests:** with miniaudio's null backend: start, run, stop, restart; a forced panic in render gives silence and the fault flag; the callback under the no-allocation harness.
- **Acceptance:** tests green; on a machine with PipeWire, `sholto-engine-cli devices` lists the same names as today's device picker (checked by the integrator on the desktop).
- **Risks:** a difference in stream properties would break `PipeWireRouter`'s port matching. The desktop check is the guard.

> **Brief W3-N2.** Give Sholto's Rust engine its sound card. In `native/sholto-engine/src/device/`, drive miniaudio 0.11.24 (vendored at `native/vendor/miniaudio/`, compiled with `cc`; reuse the FFI in `native/probe`). Implement `sh_devices_list`, `sh_device_start` and `sh_device_stop` from `docs/plans/rust-engine/frozen/abi.md`. Configure the device exactly as the C# engine does in `src/Sholto.App.Audio/AudioEngine.cs`: 32-bit float, 48 kHz, 2 or 4 channels, period in milliseconds and period count from the config, default channel map (the app's PipeWire routing depends on the port labels described in `Output/ControllerChannelLinks.cs`; do not change the map). The data callback: on entry set the CPU's flush-to-zero and denormals-are-zero bits and restore them on exit; on the first call publish the Linux thread id into the engine state; call the engine's render inside `catch_unwind`; on a panic fill the buffer with zeros, set the fault flag and from then on write silence. Nothing in the callback may allocate, lock, block or print; prove the first with the harness. Report a lost device as an event. Test against miniaudio's null backend. Add `devices` to `sholto-engine-cli`. You own only `native/sholto-engine/src/device/**` and its tests.

**W3-N3. The C# native side and the switch** · C# · L · Top · `feat/rust-engine`
- **Goal:** `IDeckPlayback` and `ILiveAudioEngine` implemented on the Rust library, and the setting that picks the engine.
- **Owns:** `src/Sholto.App.Audio.Native/**` except `NativeMethods.g.cs`; `src/Sholto.App.Audio/Output/AudioEngineOptions.cs` and `AudioEngineKind.cs` (new); `src/Sholto.Host/SholtoStackFactory.cs`, `SholtoOptions.cs`, the Host's environment options factory; `Sholto.slnx`; the architecture tests' layer map; `tests/Sholto.App.Audio.Native.Tests/**` (new).
- **Relies on:** `frozen/csharp-seam.md`, `frozen/abi.md`, W1-E's catalogue.
- **Steps:** load the library from the app's folder; check version and sizes, else refuse; `NativeDeckPlayback` with the shadow state (pending seek, asked play state) answered until `applied_seq` catches up; `BufferLoans`: pin on load, release on the release event, never before; `NativeAudioEngine`: PipeWire preparation before `sh_engine_create`, start and stop, routing calls unchanged; an events pump once per frame on the app thread (`IFrameClock`); timing summary built from the state block and `sh_timing_snapshot`; the callback stamp read from shared memory; rtkit promotion with the published thread id; the recording writer reading `sh_tap_read`; selection in the composition root; fallback to the C# engine with a log line and one event for the DJ.
- **Tests:** against a fake native layer: shadow state rules; buffers are not released before their event; a refused library selects the C# engine; options default pinned. Against the real library (CI downloads it): load, play, position advances, seek reads back at once, unload releases.
- **Acceptance:** with `SHOLTO_AUDIO_ENGINE=native` the headless Bench host loads and plays two decks and reports positions; without it nothing changes and all golden tests pass; architecture tests pass.
- **Risks:** buffer lifetime (section 11, risk 2).

> **Brief W3-N3.** Sholto now has a seam for its sound engine (`IDeckPlayback`, `IDeckPlaybackFactory`, `ILiveAudioEngine` in `src/Sholto.App.Audio/Playback/`) and a Rust library, `libsholto_engine.so`, with a C ABI (`docs/plans/rust-engine/frozen/abi.md`; C# declarations already generated in `src/Sholto.App.Audio.Native/NativeMethods.g.cs`, which you must not edit). Write the C# side in the new project `src/Sholto.App.Audio.Native`. Key rules. (1) Rust never calls C#; C# sends orders and reads state from memory the library owns. (2) Every order returns a sequence number, and each deck's state block says which was applied last: keep a shadow so `PositionSamples` reports a seek's target, and `IsPlaying` the asked-for state, until the engine has caught up; the app's logic reads these in the same frame it writes them. (3) Track and stem arrays are borrowed by the library: pin them on load, keep the pool reference, and unpin and release only when the `SH_EV_BUFFER_RELEASED` event with that buffer's id arrives; pump events once per frame on the app thread. (4) At start, check `sh_abi_version` and `sh_abi_sizes`; on any mismatch, a missing library or a failed create, log why and let the composition root build the C# engine. (5) Before creating the engine, call `IPipeWireRouter.PrepareDirectChannelStream`, as `AudioEngine` does, and keep the routing calls after start. (6) Build the timing summary, the callback stamp and thread promotion from the state block; feed the mix recording from `sh_tap_read` on the recording writer's own thread. Add `AudioEngineOptions` (default: the C# engine; a test pins it), read `SHOLTO_AUDIO_ENGINE` once in the Host, and choose the engine in `SholtoStackFactory`. Add the project to `Sholto.slnx` and to the architecture tests. Tests as listed for W3-N3 in the plan. You own only the files listed there.

**W3-X. Reference renders from the C# engine** · C# · M · Standard · `feat/rust-engine`
- **Goal:** every scenario script played on the C# engine through the seam, saved as the reference.
- **Owns:** `tools/Sholto.Interface.Bench/Scripts/**` (new), `BenchCli.cs` and `Program.cs` (this wave), `tests/golden-corpus/reference/**`, `tests/Sholto.Interface.Bench.Tests/Scripts/**` (new).
- **Acceptance:** `bench play-script <script> --out x.wav` is deterministic; references for the whole corpus are committed with a manifest of hashes; positions after every render step are written beside each WAV.

> **Brief W3-X.** Sholto has scenario scripts (`tests/golden-corpus/scripts/`, format in `docs/plans/rust-engine/frozen/script-format.md`) that describe engine orders and "render N frames" steps. Add a command to `tools/Sholto.Interface.Bench`: `play-script <script.json> --out <wav> [--engine managed|native]` that runs a script through `IDeckPlayback` and the offline renderer with a fixed block size, writes the WAV, and beside it a text file with each deck's position after every render step. For `managed`, use the existing SoundFlow-backed playback. Take the playback through `IDeckPlaybackFactory`, so that `native` needs no change in your files once that factory exists; until then `--engine native` reports that it is not available. Two runs must give identical bytes (add a test). Render the whole corpus on the managed engine and commit the results under tests/golden-corpus/reference/ with a manifest of SHA-256 hashes; keep it small (scripts are seconds long). You own only the files listed for W3-X.

**W3-P. Packaging, release and docs** · YAML, shell, Markdown · M · Standard · `feat/rust-engine`
- **Owns:** `.github/workflows/release.yml`, `.github/workflows/ci.yml` (this wave), `.github/actions/setup-sholto/action.yml`, `install.sh`, `THIRD-PARTY-NOTICES.md`, `native/about.toml`, `docs/install.md`, `docs/developers.md`, `docs/architecture/audio-engine.md` and its diagram, `tools/cloud/setup.sh`.
- **Acceptance:** a release-candidate tag on a throwaway fork or a manual workflow run produces an archive containing `libsholto_engine.so`; `objdump -T` shows no symbol newer than the chosen C library floor; the archive runs with the C# engine when the library is deleted; notices list every shipped crate and miniaudio.

> **Brief W3-P.** Sholto is gaining a Rust library, `libsholto_engine.so`, built from `native/` with cargo. Make it part of every build path. In `.github/workflows/release.yml`: build it for an older C library with `cargo zigbuild --release --target x86_64-unknown-linux-gnu.<floor>` (the floor is in `docs/plans/rust-engine/amendments.md`) and copy it into `dist/` beside `Sholto`; add a step that fails if `objdump -T` shows a required symbol version above the floor. In `ci.yml`: the `build-and-test` job downloads the library built by the `native` job and places it where the tests look. In `.github/actions/setup-sholto/action.yml` and `tools/cloud/setup.sh`: install the pinned Rust toolchain. In `install.sh`: build the library before publishing; if Rust is missing, warn in plain words and continue (the app then uses its built-in engine). Generate the Rust crates' licence texts with `cargo about` and merge them into `THIRD-PARTY-NOTICES.md`; add miniaudio's licence. Update `docs/install.md` (nothing new is needed at run time; building from source optionally needs Rust), `docs/developers.md` (the `native/` layout, regenerating bindings, running the scenario corpus on both engines) and `docs/architecture/audio-engine.md`. Write for a non-technical Linux user where the page is for users. You own only the files listed for W3-P.

---

#### Wave 4

**W4-V1. The same-sound run** · Rust (and reports) · L · Top · `feat/rust-engine`
- **Goal:** every script in the corpus matches its reference at its level, positions included.
- **Owns:** during wave 4, the only package that may edit `native/sholto-dsp/**` and `native/sholto-engine/src/{deck,chain,engine,render,control}`; `tests/golden-corpus/results/**`; `tests/Sholto.App.Audio.Native.Tests/Corpus/**`.
- **Steps:** run the corpus on both engines; for each difference find the first differing sample, name the unit, fix the Rust (never the reference); where the C# engine's behaviour looks like a bug, record it and match it anyway, and list it for the maintainer.
- **Acceptance:** a results table, one row per script: level, largest difference, pass. A CI test runs the corpus on both engines.
- **Risks:** the long tail. This is the package most likely to grow.

> **Brief W4-V1.** Sholto has two sound engines, the C# one and a new Rust one, and a corpus of scenario scripts with reference renders from the C# engine (`tests/golden-corpus/`). Make the Rust engine match. Run every script with `sholto-engine-cli play` and compare with `sholto-engine-cli compare` at the level the script declares (A: bit-identical; B: within 1e-6; C: within 1e-4), and compare the position files exactly. For each failure, find the first differing sample, work out which unit and which line of the C# it comes from, and fix the Rust. The C# engine is the reference even where it looks wrong: match it, and add the case to `tests/golden-corpus/results/oddities.md` for the maintainer. Never regenerate a reference and never widen a level; if a level truly cannot be met, write up why with the evidence. Add a test that runs the corpus on both engines in CI. During this wave you are the only job allowed to change the Rust sound code. Deliver tests/golden-corpus/results/table.md: one row per script with its level, the largest difference and pass or fail.

**W4-V2. Property tests and fuzzing** · Rust · M · Standard · `feat/rust-engine`
- **Owns:** `native/sholto-engine/tests/prop_*.rs`, `native/fuzz/**`, `.github/workflows/ci.yml` (this wave: a short fuzz smoke step and the RealtimeSanitizer job).
- **Acceptance:** the properties of section 6.2 item 4 pass for 10,000 cases each; each fuzz target runs 10 minutes in CI and one hour locally with no crash; Miri passes on `sholto-dsp` and the queue tests.

> **Brief W4-V2.** Harden Sholto's Rust sound engine (`native/`). (1) Property tests with `proptest` in `native/sholto-engine/tests/`: for random valid order sequences and block sizes, output is finite, never above the limiter ceiling, positions stay inside the track, replaying the same sequence gives identical bytes, and rendering in one block equals rendering in several wherever the engine promises that. (2) Fuzz targets with `cargo-fuzz` in `native/fuzz/`: arbitrary byte streams decoded into ABI calls, including wrong deck numbers, enormous and not-a-number values, loads, stem switches and unloads in any order, buffers "released" late, and a full order queue. The engine must not crash, hang, or read a buffer after reporting it released; build a debug mode that records released buffer ids and panics on a late read. (3) Run Miri on `sholto-dsp` and on the queue tests. (4) Add a CI job that runs the engine's render under RealtimeSanitizer (`rtsan-standalone`), report-only for now. Fix what you find only in files you own; report the rest with a failing test case.

**W4-V3. Long runs under load** · C# · M · Standard · `feat/rust-engine`
- **Owns:** `tools/Sholto.Interface.Bench/Soak/**` (new), `tests/Sholto.Interface.Bench.Tests/Soak/**` (new). (Its one registration line in `BenchCli.cs` is added by W4-V4.)
- **Acceptance:** `bench soak --engine native --decks 4 --hours 8 --load heavy` ends with zero faults and zero dropped orders, and prints longest gaps for the native thread with and without the .NET load; the same for `--engine managed` beside it. A 2-minute version runs in CI as a Timing test.

> **Brief W4-V3.** Add a soak test to Sholto's developer tool `tools/Sholto.Interface.Bench`: a class under `Soak/` that plays N decks with generated tracks and stems on a chosen engine (`managed` or `native`) in real time through the null sound device at a 128-frame block, while a .NET thread allocates in one of three patterns (steady garbage over 150 MB of standing objects; 10 MB of new lasting objects every 3 seconds; a track-sized array every 3 seconds), and while a script presses controls (seeks, loops, stem mutes, effect holds, loads on one deck). Every minute and at the end, report: faults, dropped orders, late callbacks, the longest callback gap, and the .NET runtime's total and longest pause. Run each load once with the allocating thread off, as the control. Pass for the native engine: zero faults, zero dropped orders, and a longest gap within twice the control's. Add a 2-minute version as a test tagged `[Trait("Category", "Timing")]`. You own only the files under `Soak/`; hand the integrator the one line that registers the command.

**W4-V4. Bench on the new engine** · C# · M · Standard · `feat/rust-engine`
- **Owns:** `tools/Sholto.Interface.Bench/BenchCli.cs`, `Program.cs` (this wave), `Headless/**`, `Scratch/**`, `LoadStall/**`, `Behaviour/**`, and their tests.
- **Acceptance:** `render`, `headless`, `scratch`, `latency`, `load-stall` accept `--engine native`; the scratch probe's measures on native are within the existing tests' limits; `load-stall` on native shows no late callback while .NET collects.

> **Brief W4-V4.** Sholto's developer tool `tools/Sholto.Interface.Bench` renders decks, runs scripted controller gestures and measures scratching, input latency and whether a track load stalls the other deck. Give its commands (`render`, `headless`, `scratch`, `latency`, `load-stall`) an `--engine managed|native` option that selects the sound engine through the same factories the app uses, defaulting to `managed`. Then run each measuring command on both engines and add tests: the scratch probe's numbers on the native engine stay inside the limits the existing tests already use; `load-stall` on the native engine reports no late callback and identical output with and without the loads. Register the soak command from `Soak/` (one line, supplied by the integrator). You own only the files listed for W4-V4.

---

#### Wave 5

**W5-T. The setting, for the trial** · C# · S · Standard: a saved setting and a row in Settings to pick the engine (with a harness screenshot, as the repository's rules require for anything visible), the CHANGELOG line under New, a few words in the README's features table and a bullet in `docs/features.md`. The agent must find the settings view files itself; I did not read `Sholto.Interface.MainUI`.

**W5-M. The maintainer's trial** · section 6.3. Then: approve the default switch, or send back findings.

**Later, its own plan:** removing the C# engine.

---

## 10. While both engines exist

- **Sound features pause.** Any change to how Sholto sounds or to deck transport would have to be made twice and proved twice. From the start of wave 2 until the trial ends, changes under `src/Sholto.App.Audio/{Resampling,TimeStretch,Scratching,Stems,Effects,Mixing,Output}` are bug fixes only, each with a matching change and a new corpus script. This fits the maintainer's stated plan to pause features for a month.
- **A sound bug found in the C# engine during the port** is fixed in C# first, its reference regenerated on purpose (the existing `SHOLTO_GOLDEN_REGEN` rule: listen, then say so in the commit), then matched in Rust.
- **CI runs the corpus on both engines** on every pull request into `main`.

## 11. Risks, in order

1. **The long tail of differences.** SoundFlow's player has behaviour at the edges that Sholto's source does not spell out, and the deck code has years of fixes encoded in call order. *Guard:* the seam first (W1-A) with bit-identical goldens; scripts at the ABI level; one owner for the chase (W4-V1); the oddities list.
2. **Track memory shared across the boundary.** A buffer released while Rust still reads it is a crash with no .NET trace, and it may only show under a rare timing. *Guard:* one ownership rule; release only on the engine's event; the fuzz target with poisoned ids; the soak with loads on one deck; pinned arrays are large-object arrays the collector does not move.
3. **Two engines to keep in step.** *Guard:* section 10; the both-engines CI test; a short dual period.
4. **The library fails to load on an older Linux.** *Guard:* build against an old C library; the symbol check in CI and release; a clean fallback to the C# engine.
5. **PipeWire routing stops matching.** Stream names, port labels or timing of port appearance may differ from SoundFlow's. *Guard:* same miniaudio version and settings; W3-N2's desktop check; `PipeWireRouter` already retries for 3 seconds.
6. **A fault in native code leaves no crash log.** Sholto records .NET errors; a native crash bypasses that. *Guard:* no `unsafe` in the sound code; panics caught and reported; lints against the usual panic sources. A true memory fault in the small `unsafe` layer would still be silent: that is a residual risk.
7. **Unreviewed `unsafe` and interop written by agents.** *Guard:* `unsafe` confined to two modules; Miri, fuzzing and the sanitiser; generated bindings instead of hand-written ones.
8. **Maths library differences** make some effects level C rather than exact. *Guard:* the `libm` crate gives the same result on every machine, which is better than today's dependence on the system's; the tolerance and its reasoning already exist in the golden tests.
9. **The gate shows the PC cannot hold a small buffer anyway.** Then Rust buys insurance only. *Guard:* that is what the gate is for; stop there.
10. **CI time and complexity grow.** *Guard:* cargo cache; the native job runs beside the .NET one.
11. **RealtimeSanitizer support for Rust is young** (0.3.0). *Guard:* report-only at first; the `no_std` crate and the allocation harness do not depend on it.

## 12. When to abandon part way

Stop, keep what is useful, and stay on C# if any of these happens:

- **The gate says do not build.** Kept: G0's stop logging, and the .NET settings if run D was clean.
- **After wave 1:** W1-A cannot land without regenerating a golden fixture. The seam is not clean enough; rethink before any Rust.
- **After wave 2:** more than two units miss their comparison level for reasons that would need the C# reference changed.
- **After wave 4:** the 8-hour soak shows a fault, or the native thread's longest gap is not at least five times shorter than the C# engine's under the same load; or W4-V1 is still finding new differences after three rounds.
- **In the trial:** the maintainer finds a difference in feel or sound that two rounds of fixes do not remove.
- **At any time:** an urgent sound fix is blocked twice by having to be made in both engines.

What survives abandonment and is worth having anyway: the seam (`IDeckPlayback`), the scenario corpus and unit vectors (today's goldens do not cover stems, loops or key lock), the stop logging, the effect table.

## 13. Questions only the owner can answer

1. **Do you want less delay when you scratch, or only insurance against dropouts?** It decides which gate rule applies.
2. **What is the oldest Linux you want Sholto to run on?** For example Ubuntu 20.04 or 22.04. It decides how the library is built.
3. **Can sound features pause** from the start of the Rust work until your trial is over, apart from bug fixes?
4. **Is it acceptable to ship one release with both engines** and a setting, the old one as default?

---

## 14. The wider roadmap: slicing Sholto off C# one piece at a time

Asked: if Sholto ever moved away from C#, which large pieces could go to Rust one at a time, with the app working and releasable after each? Each cut below was checked against the project references in the `.csproj` files, not folder names.

### 14.1 The slices

| # | Slice | Contains (lines of C#) | Gains from Rust | How cleanly it cuts today | Depends on | The join it needs | Own process? | Risk | Verdict |
|---|---|---|---|---|---|---|---|---|---|
| 1 | **Live sound engine** | 4,534 that move and 3,146 split, inside `Sholto.App.Audio` (12,694) | No runtime stops on the sound thread; room for a smaller buffer | Not at a project line: the audio project also holds analysis orchestration, decoding and routing. Clean at the control/sound line inside it, once W1-A is done | Decoded buffers from C# | This plan's C ABI | No. Same process: it shares track memory | High, managed by this plan | **Worth it if the gate says so** |
| 2 | **Scratch fast path** | About 600: `ScratchEngine`, `Platter`, `PlatterTickWindow`, `JogSeek`, `DeckScratch`, plus the jog part of controller input | Jog to sound without waiting for a screen frame or a runtime stop | Poorly: platter state is read by Magnalock, loops and transitions on the app thread | Slice 1 | Controller jog messages into the engine; scratch state back to C# | No | Medium | **Optional**, only if scratching still feels late after slice 1 |
| 3 | **Decoding** | 560 in `Decoding/`, 67 `StemDecoder`, 190 buffer pool | Drops NAudio, NLayer and SoundFlow; decode into memory the collector never sees, so the pool is no longer needed | Cleanly: one interface, `IAudioFileDecoder` | ffmpeg stays a process; a Rust decoder (symphonia 0.6.1 is MPL-2.0, which needs a licensing decision) | Buffers owned by the engine; C# analysis reads them through a span | Could be, but no reason | Low to medium | **Optional** |
| 4 | **Installer** | 353 `Sholto.Setup`, 1,861 `Sholto.App.Setup` | A small download instead of a .NET runtime in the installer | Cleanly: its own program already | Release layout | None: files and a command line | Already is | Low | **Optional**, independent, any time |
| 5 | **Analysis and beat tracking** | 6,042 `Sholto.App.Analysis`, 2,288 `Sholto.App.BeatTracking`, 566 `TrackAnalysisRun`, 127 batch | Nothing on the GPU path (ONNX Runtime does the work; its Rust binding, ort, is still 2.0.0-rc.15). Some speed for the built-in C# beat network on the processor | Fairly: results are plain records stored in the database | Decoding; ONNX Runtime | Results as records; progress reports | Yes, like the stem worker | Medium | **Not worth it** on its own |
| 6 | **Stem worker** | 1,684 `Sholto.StemWorker` | Nothing: the model runtime does the work | Cleanest in the app: a separate program that reads and writes files | ONNX Runtime GPU | Files and a command line, as now | Already is | Medium (the binding) | **Not worth it** |
| 7 | **Controller, keyboard and lights** | 2,668 + 2,808 controller and mappings, 226 keyboard | Nothing for buttons and lights. (Jog timing is slice 2.) | Cleanly by references: it depends only on `Sholto.Data` | A MIDI crate (midir 0.11.2, MIT) | The command and event bus across the language line | Could be | Low | **Not worth it** before slice 9 |
| 8 | **Library, storage and the AI bridge** | 9,866 storage, 841 library, 5,623 MCP | Nothing: disk and database bound. The bridge is already its own program | Storage: poorly, every query type crosses. Bridge: cleanly | rusqlite 0.44 (MIT); rmcp 3.17 (Apache-2.0) | A wide query interface, or the bus | Bridge: already is | Medium | **Not worth it** |
| 9 | **App core and screens** | 19,106 `Sholto.App`, 3,447 `Sholto.Data`, 3,644 `Sholto.Host`; screens 29,060 plus 8,589 XAML, faceplate 2,444 | Core: the compiler checks state handling. Screens: nothing, and Avalonia is lost | Core and screens meet at the bus (`Sholto.Data`), which is a clean line by design. But everything else hangs off the core | A Rust screen toolkit (Slint 1.19.1: GPL-3.0-only or its own licences, which needs a look beside Sholto's "or later" and commercial terms) | The whole bus, if done separately; none if done together | No | Very high | **Only if leaving C# for good** |

### 14.2 Recommended order, and why

1. **Live sound engine.** The only slice with a gain that C# cannot give.
   - **Stopping point A.** Sensible to stay here for good: the part that must never stall is out of the runtime's reach, and C# keeps what it is best at.
2. **Scratch fast path**, only if wanted after living with slice 1.
3. **Decoding.** It removes three packages and the buffer pool, and lets the engine own its memory.
   - **Stopping point B.** Also sensible for good: everything that touches samples is native; C# is screens, decisions and data.
4. **Installer**, whenever convenient. It touches nothing else.
5. Only with a decision to leave C#: **analysis and beat tracking**, then the **stem worker** (both can be separate programs, so each is releasable alone).
6. Last, and together: **app core, controller, library, storage, AI tools and screens.** The core is the hub. Moving any spoke before it means building a bridge for the bus and then deleting it.

**Why this order.** It goes from the piece with the most to gain and the narrowest join, to pieces with nothing to gain and the widest. The app is releasable after each of 1 to 5 because each has a small, testable join (a C ABI, a span, files and a command line).

### 14.3 Joins that would be built and then thrown away

- **A bus bridge for the controller** (slice 7 before slice 9): commands and events serialised across the language line, deleted when the core moves. *Avoid:* do 7 with 9. The jog path of slice 2 joins to the engine, not the bus, so it is not wasted.
- **A query interface for storage** (slice 8 before slice 9): wide, and only the core calls it. *Avoid:* do 8 with 9.
- **Pinned C# arrays for track memory** (slice 1 before slice 3). *Avoid:* the ABI's buffer is a plain pointer, length and id with a release event; it does not care who allocated it. When decoding moves, the allocator changes and the ABI does not.
- **The C# side of the engine** (`Sholto.App.Audio.Native`, slice 1) is deleted at slice 9. That is unavoidable and small.
- **`IDeckPlayback`** survives every slice until 9.

### 14.4 Data for the diagram

Boxes, numbered in slicing order, with verdicts:

1. **Sound engine** · worth it if the gate says so
2. **Scratch fast path** · optional
3. **Decoding** · optional
4. **Installer** · optional, any time
5. **Analysis and beats** · not worth it alone
6. **Stem worker** · not worth it
7. **Controller and lights** · only with 9
8. **Library, storage, AI bridge** · only with 9
9. **App core and screens** · only if leaving C#

Links (who talks to whom):
- 7 Controller -> 9 App core (commands in, light states back)
- 9 App core -> 1 Sound engine (orders; position and levels back)
- 7 Controller -> 2 Scratch fast path -> 1 Sound engine (jog, once slice 2 exists)
- 3 Decoding -> 1 Sound engine (track and stem samples)
- 9 App core -> 3 Decoding (which file to load)
- 3 Decoding -> 5 Analysis and beats (samples)
- 5 Analysis and beats -> 6 Stem worker (starts it; files back)
- 5 Analysis and beats -> 8 Library and storage (results saved)
- 9 App core <-> 8 Library, storage, AI bridge (tracks, cues, settings; AI tools send commands)
- 4 Installer: stands alone

Stopping points to mark: after box 1, and after box 3.

---

## 15. The plan, reread as a hostile reviewer

What I found on rereading, and what I changed.

1. **"Bit-identical" was assumed for the sinc read.** My own benchmark's checksums differed in the fourth figure because the two languages added the eight lanes in different orders. *Changed:* three comparison levels; W1-B pins .NET's lane order before any port; level B is the fallback, stated in advance.
2. **A queue breaks read-after-write.** The first draft had C# read position from the engine only. `DeckSession`, `MagnetLock` and `ManualLoopControl` read in the same frame they write. *Changed:* sequence numbers, `applied_seq`, and a shadow in the C# deck.
3. **Vectors need the C# code to run, and NuGet is blocked in some workspaces.** *Changed:* vectors and references are committed files produced by CI; Rust packages need only cargo.
4. **The library would not load on older systems.** The first draft built it on the CI image. *Changed:* build against an old C library, with a check.
5. **Wave-2 packages would have collided on `lib.rs` and `mod.rs`.** *Changed:* W1-C creates every module file empty; later packages never edit a shared file.
6. **The seam refactor could itself change the sound, and nothing would notice for stems and loops**, which today's goldens do not cover. *Partly open:* W1-A is gated on the six existing goldens only. W1-X's provider and effect vectors cover the units, but deck-level stems and loops are first covered by W3-X, after the seam. *Mitigation added:* W1-X exports its provider vectors from `develop` **before** W1-A merges, and again after; the two sets must be identical. The integrator checks this.
7. **Effect parameter rules would have lived in two places.** *Changed:* in Rust for the native engine, with W1-E's table pinned against both.
8. **A fault left the DJ in silence with no way back.** *Changed:* fault event, a message, and "restart sound" through the existing device-switch path. Not an automatic engine swap, and I say why.
9. **The gate assumed real-time priority.** Without it every number is noise. *Changed:* step 1 of the checklist.
10. **The gate's thresholds are judgement, not science.** They are round numbers chosen so that "build" and "do not build" are far apart, with an "unclear, repeat" band between. I would rather say that than pretend they are derived.
11. **SuppressGCTransition was tempting for the small calls.** Microsoft's conditions rule it out for anything that takes a lock. *Changed:* not used; state is read from memory with no call instead.
12. **The promoter and the clock.** The C# promoter needs the sound thread's id, and the stamp's ticks must be on the clock C# reads. *Changed:* both are in the state block, and a test compares `sh_now_ticks` with `Stopwatch`.
13. **Sizes instead of durations hide how big this is.** Plainly: five L packages (W1-A, W2-R3, W3-N1, W3-N3, W4-V1), all on one of the two critical paths. It is a large project even with many agents, and the maintainer's trial is not compressible.
14. **Is slice 1 worth it at all if run D is clean?** No, and the plan says so in the gate. The cheapest outcome of this document is three env-var runs.

Still weak after the fixes:
- SoundFlow's player semantics are known only by observation. W4-V1 may be larger than L.
- The 8-hour soak and the trial will find things no script predicted.
- I did not read the tests (about 104,000 lines), most of `Sholto.App`, the screens, or `Sholto.Data`'s messages. The seam package may find callers I have not seen.

---

## Appendix A. What was read

**Read in full:** every source file in `src/Sholto.App.Audio` (200 files, 12,694 lines) and `src/Sholto.App.Dsp` (6 files, 109 lines). "Doc-comment blocks skipped" means I read all code and inline comments but not the `///` blocks, to keep within reading limits; for those files the plan relies on the code.

**Read as code with doc-comment blocks skipped:** the 35 files in `src/Sholto.App` that use the audio project, all of `src/Sholto.App/Performance` (43 files) and `src/Sholto.App/Mixer` (8 files): 83 files, 6,435 lines (table A.2).

**Read in part:**
- `tests/Sholto.App.Audio.Golden`: `GoldenAudioTests.cs`, `GoldenReference.cs`, `DeterminismTests.cs` in full; `Scenarios.cs`, `Signal.cs` and the rest not read.
- `tools/Sholto.Interface.Bench`: `Rendering/OfflineRenderer.cs`, `RenderSession.cs` in full, `BenchDeckFactory.cs` in part; the other 4,400 lines not read (file list and sizes only).
- `src/Sholto.Host/SholtoStackFactory.cs`: the audio wiring lines only, by search.
- `.github/workflows/ci.yml` in full; `release.yml` lines 28 to 125; `install.sh` in full; `.github/actions/setup-sholto/action.yml` in full.
- `docs/developers.md` and `docs/architecture/audio-engine.md`: the audio sections.

**Not read:**
- The tests, apart from the three files above: about 104,000 lines in 26 projects, including `tests/Sholto.App.Audio.Tests` (175 files, 12,844 lines) and `tests/Sholto.App.Tests` (330 files, 29,291 lines). I know what they cover only from names, from commit messages, and from the documentation.
- The rest of `src/Sholto.App` (about 12,600 lines): browsing, lifecycle, set lists, transitions, glance, vocal clash and others. They reach sound only through `IDeckSession`, by the references I checked, but I did not read them.
- `src/Sholto.Data` (3,447 lines): folder sizes only.
- `src/Sholto.Interface.*`, `Sholto.App.Storage`, `Sholto.App.Analysis`, `Sholto.App.BeatTracking`, `Sholto.StemWorker`, `Sholto.App.Setup`, `Sholto.Interface.Mcp`, `Sholto.McpBridge`: project references, package lists and line counts only. Section 14 rests on those, not on reading the code.
- openDJ was not consulted for this plan.

### A.1 `src/Sholto.App.Audio` and `src/Sholto.App.Dsp`

Totals for the audio project: moves 4,534 lines (39 files); split 3,146 (28); stays 4,919 (129); stays only for the C# engine 95 (4). The DSP project's 6 files (109 lines) stay and are copied or mirrored in Rust.

| File | Lines | Read in full | Fate |
|---|---|---|---|
| `src/Sholto.App.Audio/AudioEngine.cs` | 298 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/BatchAnalysis/BatchAnalysisOptions.cs` | 10 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/BatchAnalysis/BatchAnalyzer.cs` | 127 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/BatchAnalysis/BatchTrackProgress.cs` | 8 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/BatchAnalysis/BatchTrackState.cs` | 14 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/BatchAnalysis/IBatchAnalyzer.cs` | 18 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decks/BeatgridSnapshot.cs` | 8 | yes | stays |
| `src/Sholto.App.Audio/Decks/Deck.cs` | 572 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Decks/DeckBeatgrid.cs` | 420 | yes | stays |
| `src/Sholto.App.Audio/Decks/DeckFactory.cs` | 87 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Decks/DeckLooping.cs` | 398 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Decks/DeckLoopingExtensions.cs` | 82 | yes | stays |
| `src/Sholto.App.Audio/Decks/DeckMixer.cs` | 280 | yes, code; doc-comment blocks skipped | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Decks/DeckPorts.cs` | 28 | yes | stays |
| `src/Sholto.App.Audio/Decks/IDeckBeatgrid.cs` | 49 | yes | stays |
| `src/Sholto.App.Audio/Decks/IDeckFactory.cs` | 25 | yes | stays |
| `src/Sholto.App.Audio/Decks/IDeckLooping.cs` | 54 | yes | stays |
| `src/Sholto.App.Audio/Decks/IDeckMixer.cs` | 37 | yes | stays |
| `src/Sholto.App.Audio/Decks/IDeckPlayhead.cs` | 11 | yes | stays |
| `src/Sholto.App.Audio/Decks/IDeckPorts.cs` | 25 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decks/IDeckReset.cs` | 7 | yes | stays |
| `src/Sholto.App.Audio/Decks/IDeckVocalEdits.cs` | 11 | yes | stays |
| `src/Sholto.App.Audio/Decks/IEngineDeck.cs` | 14 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Decks/ITransportControl.cs` | 26 | yes | stays |
| `src/Sholto.App.Audio/Decks/LoopOptions.cs` | 25 | yes | stays |
| `src/Sholto.App.Audio/Decks/LoopRegion.cs` | 16 | yes | stays |
| `src/Sholto.App.Audio/Decks/TransportControl.cs` | 61 | yes, code; doc-comment blocks skipped | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Decoding/AudioDecoderFactory.cs` | 26 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/AudioFileDecoder.cs` | 44 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/FallbackDecodeStrategy.cs` | 39 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/FfmpegDecodeStrategy.cs` | 104 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/FlacDecodeStrategy.cs` | 55 | yes, code; doc-comment blocks skipped | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Decoding/IAudioDecodeStrategy.cs` | 20 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/IAudioDecoderFactory.cs` | 8 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/IAudioFileDecoder.cs` | 23 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/INAudioDecoding.cs` | 16 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/IPlaybackProviderFactory.cs` | 23 | yes, code; doc-comment blocks skipped | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Decoding/Mp3DecodeStrategy.cs` | 22 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/NAudioDecoding.cs` | 89 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/PlaybackProviderFactory.cs` | 51 | yes, code; doc-comment blocks skipped | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Decoding/PooledSampleStreamExtensions.cs` | 63 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Decoding/WavDecodeStrategy.cs` | 21 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/DropoutOptions.cs` | 35 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/DropoutReporter.cs` | 44 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/DropoutWatchingTimingReporter.cs` | 56 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/IDropoutReporter.cs` | 11 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/IOwnStreamFactory.cs` | 8 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/IOwnStreamLocator.cs` | 8 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/IPipeWireXrunMonitor.cs` | 8 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/IPwTopFeed.cs` | 8 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/IPwTopRowFactory.cs` | 11 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/NoPipeWireXrunMonitor.cs` | 13 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/OwnStream.cs` | 6 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/OwnStreamFactory.cs` | 30 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/PipeWireXrunMonitor.cs` | 101 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/PwDumpOwnStreamLocator.cs` | 33 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/PwTopProcessFeed.cs` | 80 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/PwTopRow.cs` | 8 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Dropouts/PwTopRowFactory.cs` | 23 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Effects/BeatRepeatEffect.cs` | 172 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/BeatSyncedEffect.cs` | 85 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Effects/CrushEffect.cs` | 155 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/DeckEffect.cs` | 115 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Effects/DeckEffectFactory.cs` | 69 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Effects/EchoEffect.cs` | 159 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/EffectDriveOptions.cs` | 12 | yes | stays |
| `src/Sholto.App.Audio/Effects/EffectOutputStage.cs` | 143 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/EffectParam.cs` | 10 | yes | stays |
| `src/Sholto.App.Audio/Effects/EffectParamCurve.cs` | 19 | yes | stays |
| `src/Sholto.App.Audio/Effects/FilterSweepEffect.cs` | 148 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/FlangerEffect.cs` | 137 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/IDeckEffectFactory.cs` | 14 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Effects/IDeckEffectInfo.cs` | 22 | yes | stays |
| `src/Sholto.App.Audio/Effects/IDeckEffects.cs` | 60 | yes | stays |
| `src/Sholto.App.Audio/Effects/IEffectDsp.cs` | 18 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/IEffectOutputStage.cs` | 18 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/ITempoSyncedEffect.cs` | 12 | yes | stays |
| `src/Sholto.App.Audio/Effects/PadEffectOptions.cs` | 39 | yes | stays |
| `src/Sholto.App.Audio/Effects/ReverbEffect.cs` | 165 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/TransEffect.cs` | 170 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/TrimEffect.cs` | 120 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Effects/TrimOptions.cs` | 9 | yes | stays |
| `src/Sholto.App.Audio/INeedsAudioEngine.cs` | 27 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Loading/AnalysisSnapshot.cs` | 7 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Loading/ITrackAnalysisRun.cs` | 81 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Loading/ITrackLoading.cs` | 89 | yes, code; doc-comment blocks skipped | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Loading/PrestartedAnalysis.cs` | 14 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Loading/ReplacedTrack.cs` | 6 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Loading/TrackAnalysis.cs` | 75 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Loading/TrackAnalysisRun.cs` | 566 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Loading/TrackLoading.cs` | 496 | yes, code; doc-comment blocks skipped | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Mixing/BiquadEq3Band.cs` | 271 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Mixing/DjFilter.cs` | 241 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Mixing/GainStagingOptions.cs` | 26 | yes | stays |
| `src/Sholto.App.Audio/Mixing/HeadphoneMixGains.cs` | 12 | yes | stays |
| `src/Sholto.App.Audio/Mixing/IMixSource.cs` | 30 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Mixing/PeakLimiter.cs` | 144 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Mixing/SoundComponentUnityGainExtensions.cs` | 27 | yes | stays for the C# engine; deleted with it |
| `src/Sholto.App.Audio/Output/AudioBackendLogLine.cs` | 19 | yes | stays |
| `src/Sholto.App.Audio/Output/AudioDevice.cs` | 15 | yes | stays |
| `src/Sholto.App.Audio/Output/AudioOutputOptions.cs` | 16 | yes | stays |
| `src/Sholto.App.Audio/Output/ControllerChannelLinks.cs` | 31 | yes | stays |
| `src/Sholto.App.Audio/Output/ControllerSoundCard.cs` | 38 | yes | stays |
| `src/Sholto.App.Audio/Output/CueOutputRouter.cs` | 269 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Output/CueOutputRouterFactory.cs` | 41 | yes | stays for the C# engine; deleted with it |
| `src/Sholto.App.Audio/Output/HandoverFeed.cs` | 77 | yes, code; doc-comment blocks skipped | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Output/IAudioBackendProbe.cs` | 10 | yes | stays |
| `src/Sholto.App.Audio/Output/IAudioOutput.cs` | 8 | yes | stays |
| `src/Sholto.App.Audio/Output/IAudioOutputEnumerator.cs` | 6 | yes | stays |
| `src/Sholto.App.Audio/Output/IControllerSoundCard.cs` | 15 | yes | stays |
| `src/Sholto.App.Audio/Output/ICueOutputRouterFactory.cs` | 17 | yes | stays for the C# engine; deleted with it |
| `src/Sholto.App.Audio/Output/IHandoverTarget.cs` | 14 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Output/MasterRoute.cs` | 7 | yes | stays |
| `src/Sholto.App.Audio/Output/MiniAudioBackendProbe.cs` | 39 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Output/MiniAudioOutputEnumerator.cs` | 27 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/PipeWire/IPipeWireRouter.cs` | 45 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/PipeWire/IProcessEnvironment.cs` | 9 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/PipeWire/LibcProcessEnvironment.cs` | 23 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/PipeWire/PipeWireOwnPorts.cs` | 67 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/PipeWire/PipeWireRouter.cs` | 309 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Recording/IMasterTap.cs` | 10 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Recording/IMixRecorder.cs` | 18 | yes | stays |
| `src/Sholto.App.Audio/Recording/IMixRecordingPaths.cs` | 13 | yes | stays |
| `src/Sholto.App.Audio/Recording/IMixRecordingWriter.cs` | 17 | yes | stays |
| `src/Sholto.App.Audio/Recording/IMixRecordingWriterFactory.cs` | 7 | yes | stays |
| `src/Sholto.App.Audio/Recording/IStereoSampleReader.cs` | 12 | yes | stays |
| `src/Sholto.App.Audio/Recording/IStereoSampleRing.cs` | 4 | yes | stays |
| `src/Sholto.App.Audio/Recording/IStereoSampleRingFactory.cs` | 7 | yes | stays |
| `src/Sholto.App.Audio/Recording/IStereoSampleWriter.cs` | 9 | yes | stays |
| `src/Sholto.App.Audio/Recording/IWavSink.cs` | 10 | yes | stays |
| `src/Sholto.App.Audio/Recording/IWavSinkFactory.cs` | 8 | yes | stays |
| `src/Sholto.App.Audio/Recording/MixRecorder.cs` | 32 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Recording/MixRecordingOptions.cs` | 20 | yes | stays |
| `src/Sholto.App.Audio/Recording/MixRecordingPaths.cs` | 38 | yes | stays |
| `src/Sholto.App.Audio/Recording/MixRecordingWriter.cs` | 115 | yes | stays |
| `src/Sholto.App.Audio/Recording/MixRecordingWriterFactory.cs` | 14 | yes | stays |
| `src/Sholto.App.Audio/Recording/NullMasterTap.cs` | 10 | yes | stays for the C# engine; deleted with it |
| `src/Sholto.App.Audio/Recording/StereoSampleRing.cs` | 55 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Recording/StereoSampleRingFactory.cs` | 12 | yes | stays |
| `src/Sholto.App.Audio/Recording/WavSink.cs` | 27 | yes | stays |
| `src/Sholto.App.Audio/Recording/WavSinkFactory.cs` | 7 | yes | stays |
| `src/Sholto.App.Audio/Resampling/PolyphaseSincReader.cs` | 271 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Resampling/SincKernel.cs` | 91 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Scheduling/AudioPriorityOptions.cs` | 18 | yes | stays |
| `src/Sholto.App.Audio/Scheduling/AudioThreadPromoter.cs` | 47 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Scheduling/IAudioThreadPromoter.cs` | 9 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Scheduling/IRealtimeKit.cs` | 11 | yes | stays |
| `src/Sholto.App.Audio/Scheduling/NullRealtimeKit.cs` | 13 | yes | stays |
| `src/Sholto.App.Audio/Scheduling/RtkitRealtimeKit.cs` | 69 | yes | stays |
| `src/Sholto.App.Audio/Scratching/DeckScratch.cs` | 121 | yes, code; doc-comment blocks skipped | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Scratching/DeckScratchFactory.cs` | 16 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Scratching/IDeckScratch.cs` | 14 | yes | stays |
| `src/Sholto.App.Audio/Scratching/IDeckScratchControl.cs` | 14 | yes | stays |
| `src/Sholto.App.Audio/Scratching/IDeckScratchFactory.cs` | 17 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Scratching/ScratchDataProvider.cs` | 281 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Stems/CheckedStemMixtureBalancer.cs` | 35 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/IStemControl.cs` | 32 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/IStemMixtureBalancer.cs` | 10 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/IStemMixtureCheck.cs` | 9 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/IStemsStatusFactory.cs` | 10 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/StemControl.cs` | 103 | yes, code; doc-comment blocks skipped | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Stems/StemDecoder.cs` | 67 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/StemFadeIn.cs` | 61 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Stems/StemLoopBounds.cs` | 15 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Stems/StemLoopCrossfade.cs` | 70 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Stems/StemLoopTail.cs` | 19 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Stems/StemMixDataProvider.cs` | 544 | yes, code; doc-comment blocks skipped | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Stems/StemMixtureAgreement.cs` | 8 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/StemMixtureBalancer.cs` | 63 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/StemMixtureCheck.cs` | 137 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/StemMixtureOptions.cs` | 21 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Stems/StemsStatusFactory.cs` | 29 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Tempo/DeckTempo.cs` | 89 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/Tempo/IDeckTempo.cs` | 36 | yes | stays |
| `src/Sholto.App.Audio/Tempo/ITempoMath.cs` | 16 | yes | stays |
| `src/Sholto.App.Audio/Tempo/IVarispeedProvider.cs` | 31 | yes, code; doc-comment blocks skipped | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Tempo/TempoMath.cs` | 29 | yes | stays |
| `src/Sholto.App.Audio/Tempo/VarispeedOptions.cs` | 35 | yes | stays |
| `src/Sholto.App.Audio/TimeStretch/IGrainSource.cs` | 15 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/TimeStretch/IKeyLockStretcher.cs` | 19 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/TimeStretch/IKeyLockStretcherFactory.cs` | 7 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/TimeStretch/KeyLockOptions.cs` | 27 | yes, code; doc-comment blocks skipped | stays |
| `src/Sholto.App.Audio/TimeStretch/KeyLockStretcher.cs` | 229 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/TimeStretch/KeyLockStretcherFactory.cs` | 11 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/TimeStretch/StemMixGrainSource.cs` | 162 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/TimeStretch/StereoBufferGrainSource.cs` | 34 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Timing/AudioCallbackStamp.cs` | 22 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Timing/AudioTimingOptions.cs` | 31 | yes | stays |
| `src/Sholto.App.Audio/Timing/AudioTimingQueryHandler.cs` | 19 | yes | stays |
| `src/Sholto.App.Audio/Timing/AudioTimingReporter.cs` | 71 | yes | stays |
| `src/Sholto.App.Audio/Timing/AudioTimingSourceReporter.cs` | 23 | yes | stays |
| `src/Sholto.App.Audio/Timing/AudioTimingSummary.cs` | 26 | yes | stays |
| `src/Sholto.App.Audio/Timing/CallbackTimingHistogram.cs` | 42 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Timing/CallbackTimingRecorder.cs` | 59 | yes | moves to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Audio/Timing/CallbackTimingSnapshot.cs` | 46 | yes | stays |
| `src/Sholto.App.Audio/Timing/IAudioCallbackStamp.cs` | 20 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Timing/IAudioTimingReporter.cs` | 11 | yes | stays |
| `src/Sholto.App.Audio/Timing/IAudioTimingSource.cs` | 8 | yes | stays |
| `src/Sholto.App.Audio/Timing/ICallbackTimingRecorder.cs` | 16 | yes | split: control part stays, sound part moves |
| `src/Sholto.App.Audio/Timing/NullAudioTimingSource.cs` | 7 | yes | stays |
| `src/Sholto.App.Dsp/DecibelExtensions.cs` | 8 | yes | stays; mirrored in Rust |
| `src/Sholto.App.Dsp/DenormalExtensions.cs` | 24 | yes | ported to Rust; stays for analysis users |
| `src/Sholto.App.Dsp/EqualPowerCrossfade.cs` | 24 | yes | stays |
| `src/Sholto.App.Dsp/ICrossfadeCurve.cs` | 12 | yes | stays |
| `src/Sholto.App.Dsp/SmoothingExtensions.cs` | 23 | yes | ported to Rust; C# copy deleted with the C# engine |
| `src/Sholto.App.Dsp/WaveformBandFrequencies.cs` | 18 | yes | stays; mirrored in Rust, pinned by a test |

### A.2 `src/Sholto.App` files that drive or are driven by live sound

All read as code with doc-comment blocks skipped. All stay in C#. "Adapts" means W1-A changes the file to use the new seam; nothing else changes.

| File | Lines | Fate |
|---|---|---|
| `src/Sholto.App/AudioEngineFactory.cs` | 32 | stays; adapts in W1-A |
| `src/Sholto.App/Browsing/ILibraryBatchAnalyzerFactory.cs` | 11 | stays |
| `src/Sholto.App/Browsing/LibraryAnalysisRunner.cs` | 106 | stays |
| `src/Sholto.App/Browsing/LibraryBatchAnalyzerFactory.cs` | 41 | stays |
| `src/Sholto.App/CoreFactory.cs` | 142 | stays |
| `src/Sholto.App/Decks/DeckAnalysisEvents.cs` | 85 | stays |
| `src/Sholto.App/Decks/DeckAutoGain.cs` | 123 | stays |
| `src/Sholto.App/Decks/DeckChannel.cs` | 70 | stays |
| `src/Sholto.App/Decks/DeckEventPublisher.cs` | 171 | stays |
| `src/Sholto.App/Decks/DeckGain.cs` | 86 | stays |
| `src/Sholto.App/Decks/DeckHeldEffects.cs` | 107 | stays |
| `src/Sholto.App/Decks/DeckSession.cs` | 635 | stays |
| `src/Sholto.App/Decks/DeckSessionFactory.cs` | 40 | stays |
| `src/Sholto.App/Decks/DeckStemMix.cs` | 140 | stays |
| `src/Sholto.App/Decks/DeckTempoControl.cs` | 240 | stays |
| `src/Sholto.App/Decks/DeckTuneEditor.cs` | 72 | stays |
| `src/Sholto.App/Decks/IDeckSession.cs` | 307 | stays |
| `src/Sholto.App/Decks/Loops/LoopCommandHandlers.cs` | 61 | stays |
| `src/Sholto.App/Decks/Loops/ManualLoopControl.cs` | 217 | stays |
| `src/Sholto.App/Decks/MemoryCues/DeckMemory.cs` | 312 | stays |
| `src/Sholto.App/Decks/NullAudioCallbackStamp.cs` | 15 | stays |
| `src/Sholto.App/IAudioEngineFactory.cs` | 15 | stays; adapts in W1-A |
| `src/Sholto.App/Lifecycle/AppLifecycleFactory.cs` | 117 | stays; adapts in W1-A |
| `src/Sholto.App/Lifecycle/AudioOutput.cs` | 97 | stays; adapts in W1-A |
| `src/Sholto.App/Lifecycle/IAppLifecycleFactory.cs` | 12 | stays; adapts in W1-A |
| `src/Sholto.App/Lifecycle/IAudioOutput.cs` | 22 | stays |
| `src/Sholto.App/Lifecycle/OutputDeviceChooser.cs` | 162 | stays |
| `src/Sholto.App/Loading/TrackLoader.cs` | 304 | stays |
| `src/Sholto.App/Mixer/IMasterCueEngineSink.cs` | 9 | stays; adapts in W1-A |
| `src/Sholto.App/Mixer/MasterCueOutput.cs` | 38 | stays; adapts in W1-A |
| `src/Sholto.App/Performance/JogSeek.cs` | 51 | stays |
| `src/Sholto.App/Recording/MixRecording.cs` | 165 | stays |
| `src/Sholto.App/Recording/MixRecordingFolder.cs` | 66 | stays |
| `src/Sholto.App/Transitions/TakeOverWatch.cs` | 93 | stays |
| `src/Sholto.App/VocalClash/DeckVocalSnapshotReader.cs` | 32 | stays |
| `src/Sholto.App/Mixer/CueRouting.cs` | 54 | stays |
| `src/Sholto.App/Mixer/ICueRouting.cs` | 24 | stays |
| `src/Sholto.App/Mixer/IMasterCueOutput.cs` | 10 | stays |
| `src/Sholto.App/Mixer/IMixer.cs` | 13 | stays |
| `src/Sholto.App/Mixer/MixerCommandHandlers.cs` | 45 | stays |
| `src/Sholto.App/Mixer/MixerSession.cs` | 32 | stays |
| `src/Sholto.App/Performance/BackspinFeel.cs` | 67 | stays |
| `src/Sholto.App/Performance/BarPhaseError.cs` | 26 | stays |
| `src/Sholto.App/Performance/BeatPairReader.cs` | 27 | stays |
| `src/Sholto.App/Performance/BeatPosition.cs` | 5 | stays |
| `src/Sholto.App/Performance/BeatPositionReader.cs` | 59 | stays |
| `src/Sholto.App/Performance/HalfDoubleCorrectionExtensions.cs` | 13 | stays |
| `src/Sholto.App/Performance/IBackspinFeel.cs` | 32 | stays |
| `src/Sholto.App/Performance/IBarPhaseError.cs` | 16 | stays |
| `src/Sholto.App/Performance/IBeatPairReader.cs` | 8 | stays |
| `src/Sholto.App/Performance/IBeatPositionReader.cs` | 9 | stays |
| `src/Sholto.App/Performance/IJogRecencyReader.cs` | 25 | stays |
| `src/Sholto.App/Performance/IJogRecencyWriter.cs` | 14 | stays |
| `src/Sholto.App/Performance/IJogSeek.cs` | 20 | stays |
| `src/Sholto.App/Performance/IMagnalockSwitch.cs` | 23 | stays |
| `src/Sholto.App/Performance/IMagnetLock.cs` | 19 | stays |
| `src/Sholto.App/Performance/IMagnetSnap.cs` | 36 | stays |
| `src/Sholto.App/Performance/IMagnetSnapFactory.cs` | 12 | stays |
| `src/Sholto.App/Performance/IPadEffectLengths.cs` | 13 | stays |
| `src/Sholto.App/Performance/IPerformanceFactory.cs` | 18 | stays |
| `src/Sholto.App/Performance/IPerformanceTick.cs` | 10 | stays |
| `src/Sholto.App/Performance/IPhaseMeter.cs` | 11 | stays |
| `src/Sholto.App/Performance/IPlatter.cs` | 9 | stays |
| `src/Sholto.App/Performance/IScratchEngine.cs` | 18 | stays |
| `src/Sholto.App/Performance/ITempoTouches.cs` | 10 | stays |
| `src/Sholto.App/Performance/JogRecency.cs` | 46 | stays |
| `src/Sholto.App/Performance/MagnalockSwitch.cs` | 38 | stays |
| `src/Sholto.App/Performance/MagnetLinkPublisher.cs` | 20 | stays |
| `src/Sholto.App/Performance/MagnetLock.cs` | 191 | stays |
| `src/Sholto.App/Performance/MagnetSnap.cs` | 340 | stays |
| `src/Sholto.App/Performance/MagnetSnapFactory.cs` | 18 | stays |
| `src/Sholto.App/Performance/PadCommandHandlers.cs` | 124 | stays |
| `src/Sholto.App/Performance/PadEffectLengths.cs` | 68 | stays |
| `src/Sholto.App/Performance/PerformanceFactory.cs` | 46 | stays |
| `src/Sholto.App/Performance/PerformanceStack.cs` | 26 | stays |
| `src/Sholto.App/Performance/PerformanceTick.cs` | 47 | stays |
| `src/Sholto.App/Performance/PhaseMeter.cs` | 87 | stays |
| `src/Sholto.App/Performance/Platter.cs` | 73 | stays |
| `src/Sholto.App/Performance/PlatterTickWindow.cs` | 86 | stays |
| `src/Sholto.App/Performance/ScratchEngine.cs` | 268 | stays |
| `src/Sholto.App/Performance/ScratchState.cs` | 39 | stays |
| `src/Sholto.App/Performance/SetTempoBpmHandler.cs` | 18 | stays |
| `src/Sholto.App/Performance/TempoTouches.cs` | 26 | stays |

## Appendix B. Sources and evidence

**Measured or built in this session**
- The spike (section 2.4): `/home/claude/langbench/eval/spike` (`rs/` the Rust library, `cs/` the host).
- Language study and its benchmarks: `/home/claude/reports/csharp-vs-rust.md`, `/home/claude/langbench/eval/out/results2.txt`, `results3.txt`.
- Crate versions and licences: `cargo info`, run here on 25 December 2026 against crates.io.
- miniaudio's version inside SoundFlow's native library: read from `libminiaudio.so` in an extracted release (`0.11.24`).
- Reading notes: `/home/claude/langbench/eval/reading/notes.md`.

**Web**
- [miniaudio licence](https://raw.githubusercontent.com/mackron/miniaudio/master/LICENSE): public domain or MIT No Attribution.
- [SuppressGCTransition](https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.suppressgctransitionattribute): the conditions that rule it out here.
- [Single-file deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview): how native libraries are extracted, and why the library ships beside the executable instead.
- Fetched for the earlier language study and relied on again here: [rtsan-standalone](https://docs.rs/rtsan-standalone/latest/rtsan_standalone/): what it detects, its platforms and version.
- Likewise: [GC latency modes](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/latency), [background GC](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/background-gc).

**Not verified**
- csbindgen's and Rust's release pages could not be fetched in this session. What the plan says about csbindgen comes from running it here; what it says about panics and `catch_unwind` is from my own knowledge and is tested by W2-D rather than assumed.
- `DOTNET_GCgen0size` and `DOTNET_TieredCompilation` behaved as described in my runs on .NET 10.0.116; I did not re-read their documentation pages.
- Whether cargo-zigbuild's glibc targeting works with the vendored miniaudio build: W3-P and G1 find out.
