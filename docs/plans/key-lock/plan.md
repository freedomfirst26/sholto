# Key lock Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Per-deck Key lock: the tempo fader, BEAT SYNC, Magnalock and the half/double BPM click change speed without
changing the key; on by default; toggled on screen, on the FLX4 and from the keyboard.

**Architecture:** A managed random-access WSOLA stretcher (`Sholto.App.Audio/TimeStretch/`) reads grains straight out
of the in-memory track (or the gain-weighted stem sum) at whole-frame positions near a nominal playhead that advances by
exactly `speed` per output frame, so position, sync and Magnalock are untouched. Both in-memory providers pick unity,
stretched or vinyl per buffer; `Deck` arbitrates Key lock against scratching the way it already arbitrates speed. The
App keeps the state, publishes `DeckKeyLockChanged`, persists it per deck, and the interfaces send `ToggleKeyLock`.

**Tech Stack:** .NET 10, C#, SoundFlow 1.4.1 providers, Avalonia 11, xUnit.

**Spec:** [README.md](README.md) (decisions, behaviour rules, findings, deck checks). Read it first.

## Global Constraints

- The feature is called **Key lock** in every string a person reads (UI, tooltip, guide JSON, docs, changelog). Code: `KeyLock`.
- Follow `CLAUDE.md` › Code conventions: no statics (forced ones named), primary constructors, one top-level type per
  file, namespace = folder, tunables in `KeyLockOptions` read once in constructors, never on the audio thread.
- New stretcher files live in `src/Sholto.App.Audio/TimeStretch/`, namespace `Sholto.App.Audio.TimeStretch`.
- Audio thread code (`ReadBytes`, `Render`, `IGrainSource.ReadFrames`) allocates nothing and takes no locks;
  cross-thread flags use `Volatile`.
- At exactly 1.0x a deck's output stays **bit-identical** to today's unity path.
- No new external dependency (no native library, nothing in `docs/install.md` or `SetupOptions`).
- Each builder: branch from the latest `origin/develop`; TDD on the task's own new tests only; **no full test-suite runs
  between steps**; run `dotnet test Sholto.slnx` **once** at the end, put the pass/fail counts in the commit body, merge
  the latest `develop` in, then merge the work into `develop` (PR into develop, merged by the builder:
  `gh pr create -R freedomfirst26/sholto --base develop`, `gh pr merge --merge --delete-branch`). No Co-Authored-By
  trailer. Agents may commit and push.
- Files owned by another task in the same wave are not touched. If the brief turns out wrong, report back; do not redesign.

## Review Focus

1. **Stems land while a key-locked deck is pitched** (`SwitchToStemMode`): the new provider must start stretched at
   the same position with no click. Test: Task 4 `StemSwitch_keeps_key_lock_and_speed`.
2. **Seek while stretched** (hot cue, CUE, beat jump, side-ring nudge, Magnalock's phase seek): the first output after
   the seek comes from the new position, not a stale grain. Test: Task 4 `Seek_while_stretched_plays_from_the_target`.
3. **End of track while stretched**: `EndOfStreamReached` fires, nothing reads past the buffer. Test: Task 1
   `Render_stops_at_the_end_of_the_source`, Task 4 `End_of_track_while_stretched_ends_the_stream`.
4. **WIDE fader past 0.5x / 2.0x, or reverse**: vinyl with a declick at the crossover, no exception. Test: Task 4
   `Outside_the_key_lock_range_plays_vinyl`.
5. **Magnalock's per-buffer tempo corrections**: speed ramps every buffer while stretched; position must still be exact.
   Test: Task 4 `Ramping_speed_while_stretched_keeps_position_exact`.

---

## Waves

| Wave | Task | Builder | Depends on |
|---|---|---|---|
| 0 | T1 Stretcher engine | cloud | - |
| 0 | T2 Contracts (bus + tempo model) | cloud | - |
| 0 | T3 Tempo centre snap | cloud | - |
| 1 | T4 Providers + deck wiring | cloud | T1, T2 |
| 1 | T5 App state, commands, persistence | cloud | T2 |
| 1 | T6 FLX4 KEY SHIFT pad 1 + guide | cloud | T2, T3 |
| 1 | T7 Keyboard K + on-screen lock | cloud | T2 |
| 2 | T8 End-to-end measured render | cloud | T4-T7 |
| 3 | T9 Docs, changelog, README | cloud | T8 |

Wave 0 runs 3 builders at once, wave 1 runs 4. A wave starts when every task of the wave before it is merged into
`develop`.

## File ownership map

| Task | Owns (create or modify) |
|---|---|
| T1 | `src/Sholto.App.Audio/TimeStretch/*` (new), `tests/Sholto.App.Audio.Tests/TimeStretch/*` (new), `tests/Sholto.TestSupport/PitchMeter.cs` (new), `tests/Sholto.App.Audio.Tests/Sholto.App.Audio.Tests.csproj` |
| T2 | `src/Sholto.Data/SetKeyLock.cs`, `ToggleKeyLock.cs`, `DeckKeyLockChanged.cs` (new); `src/Sholto.App.Audio/IDeckTempo.cs`, `DeckTempo.cs`, `Deck.cs` (pass-through only); `IVarispeedProvider.cs`, `ScratchDataProvider.cs`, `StemMixDataProvider.cs` (flag only) |
| T3 | `src/Sholto.Interface.Controller.Mappings/DdjFlx4/DdjFlx4Mapping.cs` (tempo line only), `tests/Sholto.Interface.Controller.Tests/DdjFlx4MappingTempoCentreTests.cs` (new) |
| T4 | `ScratchDataProvider.cs`, `StemMixDataProvider.cs`, `PlaybackProviderFactory.cs`, `Deck.cs`, `DeckScratch.cs`, `IDeckScratchFactory.cs`, `DeckScratchFactory.cs`, `TrackLoading.cs`, `DeckFactory.cs`, `TimeStretch/StemMixGrainSource.cs` (new); `src/Sholto.Host/SholtoOptions.cs`, `SholtoStackFactory.cs`; `tools/Sholto.Interface.Bench/Rendering/BenchDeckFactory.cs`; `tests/Sholto.TestSupport/TestDeckFactory.cs`; `tests/Sholto.App.Audio.Tests/KeyLock*Tests.cs` (new), `tests/Sholto.Host.Tests/KeyLockOptionsRegistrationTests.cs` (new) |
| T5 | `src/Sholto.App/Decks/IDeckTempoControl.cs`, `DeckTempoControl.cs`, `DeckChange.cs`, `DeckEventPublisher.cs`, `IDeckSession.cs`, `DeckSession.cs`, `KeyLockCommandHandlers.cs` (new); `src/Sholto.App/CommandHandlersFactory.cs`; `src/Sholto.App/Lifecycle/IKeyLockSettings.cs`, `KeyLockSettings.cs` (new), `AppLifecycleFactory.cs`, `AppLifecycle.cs`; `src/Sholto.App.Settings/SettingsKeys.cs`; `tests/Sholto.App.Tests/Decks/KeyLock*Tests.cs`, `tests/Sholto.App.Tests/Lifecycle/KeyLockSettingsTests.cs` (new) |
| T6 | `DdjFlx4Mapping.cs`, `src/Sholto.Interface.Controller/ControllerEvent.cs`, `Gestures/GestureIds.cs`, `GestureRecognizer.cs`, `GestureCommandTranslator.cs`, `GestureCatalog.cs`, `ControllerFeedback.cs`; `src/Sholto.Interface.Faceplate.Devices/DdjFlx4/ddj-flx4.guide.json`; `tests/Sholto.Interface.Controller.Tests/KeyLockPad*Tests.cs` (new) |
| T7 | `src/Sholto.Interface.Keyboard/KeyboardGestureIds.cs`, `KeyboardGestureRecognizer.cs` and its command translation; `src/Sholto.Interface.MainUI/Views/DeckView.axaml` (+ `.axaml.cs`), `ViewModels/DeckViewModel.cs`, `Themes/KeyLockIcons.axaml` (new) and where icon dictionaries are merged; `tools/Sholto.Interface.MainUI.Harness/DocScreenshots/scenarios.py`, `compose.py`; `pictures/key-lock.webp` (new); `tests/Sholto.Interface.Keyboard.Tests/*KeyLock*`, `tests/Sholto.Interface.MainUI.Tests/DeckViewModelKeyLockTests.cs` (new) |
| T8 | `tests/Sholto.Interface.Bench.Tests/Headless/HeadlessKeyLockRenderTests.cs` (new), `tests/Sholto.Interface.Bench.Tests/Sholto.Interface.Bench.Tests.csproj` |
| T9 | `CHANGELOG.md`, `docs/features.md`, `docs/README.md`, `docs/deck.md`, `README.md` (only as stated in T9) |

Paths under `src/Sholto.App.Audio/` are written bare above. **Likely shared with phrase transitions**
(`docs/phrase-transitions-plan`): `DeckChange.cs`, `DeckEventPublisher.cs`, `DeckSession.cs`, `IDeckSession.cs`,
`CommandHandlersFactory.cs`, `GestureIds.cs`, `GestureRecognizer.cs`, `GestureCommandTranslator.cs`,
`ControllerEvent.cs`, `DdjFlx4Mapping.cs`, `ControllerFeedback.cs`, `ddj-flx4.guide.json`, `DeckView.axaml`,
`DeckViewModel.cs`, `SholtoOptions.cs`, `SholtoStackFactory.cs`, `CHANGELOG.md`, `docs/features.md`,
`docs/README.md`. Key lock's edits there are additive; on conflict keep both sides. Do not run a Key lock wave-1 task
and a phrase-transitions task that own the same file at the same time.

---

### Task 1: Stretcher engine (random-access WSOLA)

**Files:**
- Create: `src/Sholto.App.Audio/TimeStretch/IGrainSource.cs`, `StereoBufferGrainSource.cs`, `IKeyLockStretcher.cs`,
  `KeyLockStretcher.cs`, `IKeyLockStretcherFactory.cs`, `KeyLockStretcherFactory.cs`, `KeyLockOptions.cs`
- Create: `tests/Sholto.TestSupport/PitchMeter.cs`; add a `ProjectReference` to `Sholto.TestSupport` in
  `tests/Sholto.App.Audio.Tests/Sholto.App.Audio.Tests.csproj` if missing
- Test: `tests/Sholto.App.Audio.Tests/TimeStretch/KeyLockStretcherTests.cs`, `KeyLockOptionsTests.cs`, `PitchMeterTests.cs`

**Interfaces:**
- Produces:

```csharp
namespace Sholto.App.Audio.TimeStretch;
public interface IGrainSource
{
    int FrameCount { get; }
    // Interleaved stereo frames [startFrame, startFrame + dst.Length / 2); frames outside [0, FrameCount) are silence.
    void ReadFrames(long startFrame, Span<float> dst);
}
public sealed class StereoBufferGrainSource(float[] interleaved) : IGrainSource;   // one track buffer
public interface IKeyLockStretcher
{
    // Fills output (interleaved stereo). The nominal playhead (frames, fractional) advances by a speed that moves
    // linearly from startSpeed to endSpeed across the output, as the providers' ramps do. Returns frames written:
    // fewer than requested only when the playhead reaches FrameCount - 1. Allocation-free.
    int Render(IGrainSource source, Span<float> output, ref double positionFrames, float startSpeed, float endSpeed);
    void Reset();   // forget the previous grain (after a seek or a mode switch)
}
public interface IKeyLockStretcherFactory { IKeyLockStretcher Create(); }
public sealed class KeyLockStretcherFactory(IOptions<KeyLockOptions> options) : IKeyLockStretcherFactory;
public sealed class KeyLockOptions
{
    public int WindowFrames { get; set; } = 1536;        // 32 ms grain; hop is WindowFrames / 2
    public int SearchFrames { get; set; } = 256;         // ±5.3 ms similarity search
    public int CorrelationDecimation { get; set; } = 4;  // coarse search step and sample stride
    public double MinSpeed { get; set; } = 0.5;          // below: vinyl
    public double MaxSpeed { get; set; } = 2.0;          // above: vinyl
    public bool OnByDefault { get; set; } = true;
}
// tests/Sholto.TestSupport
public sealed class PitchMeter { public double DominantHz(ReadOnlySpan<float> mono, int sampleRate, double minHz, double maxHz); }
```

- [ ] **Step 1: Write the failing tests** (sample rate 48000, a 1000 Hz sine at amplitude 0.5 unless stated)
  - `PitchMeterTests.Finds_a_1000_Hz_sine_within_a_tenth_of_a_hertz`: 1 s of 1000 Hz → `|DominantHz(…, 800, 1300) - 1000| < 0.1`; same for 1080 Hz.
  - `KeyLockOptionsTests.Defaults_are_pinned`: the six defaults above.
  - `KeyLockStretcherTests.Pitch_stays_put_at_plus_8_percent` and `_at_minus_8_percent`: 4 s source, render 2 s in
    960-frame calls at speed 1.08 / 0.92, measure the second half: `|hz - 1000| <= 2`.
  - `Position_advances_exactly_by_speed`: render 48000 frames at 1.08 from 0 → `positionFrames == 51840` within 1e-6.
  - `Ramped_speed_advances_by_the_ramp`: one 960-frame call ramping 1.0 → 1.1 from 0 → position equals
    Σ over i = 0..959 of `1.0 + 0.1 · (i + 1) / 960` (the providers' per-frame step) within 1e-6.
  - `Render_stops_at_the_end_of_the_source`: 10000-frame source, position 9000, speed 1.08, ask 4096 → returns
    `<= ceil((9999 - 9000) / 1.08)` and `> 0`; next call returns 0.
  - `First_hop_after_reset_is_the_source_unwindowed`: position 1000 at speed 1.05 after `Reset()` → the first
    `WindowFrames / 2` output frames equal source frames 1000.. exactly (no fade-in dip).
  - `Render_allocates_nothing`: after a warm-up call, 50 calls allocate 0 bytes (use `AllocationWindows` as
    `StemMixSimdTests` does).
- [ ] **Step 2: Run them, expect compile failure.** `dotnet test tests/Sholto.App.Audio.Tests --filter "FullyQualifiedName~TimeStretch"`
- [ ] **Step 3: Implement.** `PitchMeter`: Goertzel magnitude scan in 1 Hz steps, then 0.01 Hz steps ±1 Hz around the
  peak. `KeyLockStretcher` (explicit constructor: it sizes its buffers from options) holds a W-frame periodic Hann
  window `w[n] = 0.5 - 0.5·cos(2πn/W)`, a grain buffer, a tail buffer (H = W/2 frames), an H-frame output ring and
  `_prevStart` (sentinel = none). The algorithm:

```text
Render: for each output frame i:
    if ring is empty: ProduceHop(source, positionFrames)
    output[i] = ring.next
    positionFrames += start + (end - start) * (i + 1) / n          // same per-frame step as the providers
    if positionFrames >= FrameCount - 1: return i + 1
ProduceHop(P):
    nominal = round(P)
    if no previous grain: g = nominal
    else:
        target = _prevStart + H                                      // natural 1x continuation of the last grain
        if energy(target .. target+H) < 1e-9: g = nominal
        else: coarse: lags nominal-R .. nominal+R step D, normalised cross-correlation of mono (L+R)
                      over H frames taken every D-th frame, candidate energy by a sliding sum
              fine:   lags best-D .. best+D step 1, full rate
              g = best fine lag
    read source[g .. g+W) into grain
    if no previous grain: ring = grain[0..H) unwindowed; tail = grain[H..W) · w[H..W)
    else:                 ring = tail + grain[0..H) · w[0..H); tail = grain[H..W) · w[H..W)
    _prevStart = g
```

  Grains are read at whole frames, so the stretched path never interpolates. `StereoBufferGrainSource` copies, padding
  with zeros outside the buffer.
- [ ] **Step 4: Run the same filter, expect PASS.**
- [ ] **Step 5: Commit** `feat(audio): random-access WSOLA stretcher for key lock`.

### Task 2: Contracts (bus messages, tempo model flag, provider flag)

**Files:**
- Create: `src/Sholto.Data/SetKeyLock.cs`, `ToggleKeyLock.cs`, `DeckKeyLockChanged.cs`
- Modify: `src/Sholto.App.Audio/IDeckTempo.cs`, `DeckTempo.cs`, `Deck.cs` (pass-through property only),
  `IVarispeedProvider.cs`, `ScratchDataProvider.cs`, `StemMixDataProvider.cs` (store the flag only)
- Test: `tests/Sholto.App.Audio.Tests/DeckTempoKeyLockTests.cs`

**Interfaces:**
- Produces:

```csharp
namespace Sholto.Data;
public readonly record struct SetKeyLock(int Deck, bool On, Origin Origin) : ICommand;
public readonly record struct ToggleKeyLock(int Deck, Origin Origin) : ICommand;
public readonly record struct DeckKeyLockChanged(int Deck, bool On) : IStateEvent { public int Slot => Deck; }
// Sholto.App.Audio
public interface IDeckTempo { /* existing */ bool KeyLock { get; set; } }    // default false in DeckTempo
// DeckTempo: public event Action<bool>? KeyLockChanged;  raised only when the value changes
public interface IVarispeedProvider { void SetSpeed(float speed); void SetKeyLock(bool on); }  // lock-free, any thread
```

- [ ] **Step 1: Failing tests** `DeckTempoKeyLockTests`: default false; setting true raises `KeyLockChanged(true)`
  once; setting true again raises nothing; `KeyLock` never changes `PlaybackSpeed`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.App.Audio.Tests --filter DeckTempoKeyLockTests`, expect compile failure.
- [ ] **Step 3: Implement.** Rewrite the `IDeckTempo` doc comment: tempo and pitch are now separate when Key lock is on.
  `Deck.KeyLock` passes straight to `_pitch.KeyLock` (no provider push yet: Task 4). Providers: a `private int
  _keyLock` set by `Volatile.Write`; nothing reads it yet.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Commit** `feat: key lock contracts`.

### Task 3: FLX4 tempo centre snaps to exactly 1.0x (audit F2 / recommendation 3, tempo only)

**Files:**
- Modify: `src/Sholto.Interface.Controller.Mappings/DdjFlx4/DdjFlx4Mapping.cs:237-238`
- Test: `tests/Sholto.Interface.Controller.Tests/DdjFlx4MappingTempoCentreTests.cs`

- [ ] **Step 1: Failing tests:** CC `TempoControl` value 64 → `TempoMoved.Position == 0.5` exactly; 0 → 0.0;
  127 → 1.0; positions strictly increase over 0..127.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.Controller.Tests --filter DdjFlx4MappingTempoCentreTests`, expect FAIL (64 → 0.50394).
- [ ] **Step 3: Implement** the piecewise map `v <= 64 ? v / 128.0 : 0.5 + (v - 64) / 126.0`. EQ and trim keep `/ 127`
  (out of scope).
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Commit** `fix(flx4): tempo fader centre detent plays at exactly 1.0x`.

### Task 4: Providers play key-locked; the deck arbitrates against scratching

**Files:**
- Create: `src/Sholto.App.Audio/TimeStretch/StemMixGrainSource.cs`
- Modify: `ScratchDataProvider.cs`, `StemMixDataProvider.cs`, `PlaybackProviderFactory.cs`, `Deck.cs`,
  `DeckScratch.cs`, `IDeckScratchFactory.cs`, `DeckScratchFactory.cs`, `TrackLoading.cs` (the three `SetSpeed`
  sites, today lines 255, 317, 405), `DeckFactory.cs`; `src/Sholto.Host/SholtoOptions.cs`, `SholtoStackFactory.cs`;
  `tools/Sholto.Interface.Bench/Rendering/BenchDeckFactory.cs`; `tests/Sholto.TestSupport/TestDeckFactory.cs`
- Test: `tests/Sholto.App.Audio.Tests/KeyLockProviderTests.cs` (theory over "scratch" and "stems", built like
  `VarispeedReaderTests.Make`), `KeyLockDeckTests.cs`, `tests/Sholto.Host.Tests/KeyLockOptionsRegistrationTests.cs`

**Interfaces:**
- Consumes: Task 1 `IKeyLockStretcher`, `IKeyLockStretcherFactory`, `IGrainSource`, `StereoBufferGrainSource`,
  `KeyLockOptions`; Task 2 `IVarispeedProvider.SetKeyLock`, `IDeckTempo.KeyLock`, `DeckTempo.KeyLockChanged`.
- Produces: `PlaybackProviderFactory(IOptions<LoopOptions>, IOptions<VarispeedOptions>, IKeyLockStretcherFactory,
  IOptions<KeyLockOptions>)` (the existing short constructors keep working with defaults);
  `SholtoOptions.KeyLock : IOptions<KeyLockOptions>`; `DeckFactory` takes `IOptions<KeyLockOptions>` and the deck
  starts with `KeyLock = OnByDefault`; `IDeckScratchFactory.Create(..., Func<bool> keyLock)`.

- [ ] **Step 1: Failing tests** (`KeyLockProviderTests`, 1000 Hz sine 0.5, 960-frame reads, measure with `PitchMeter`
  after the first 0.5 s):
  - `Pitch_stays_put_at_8_percent`: key lock on, speeds 1.08 and 0.92 → `|hz - 1000| <= 2`.
  - `Pitch_moves_with_key_lock_off`: same, off → 1080 ± 2 and 920 ± 2 (proves the meter sees pitch).
  - `Ramping_speed_while_stretched_keeps_position_exact`: alternate 1.03 / 1.05 every buffer for 100 buffers;
    `Position / 2` equals the sum of the per-frame steps within 1 frame.
  - `Unity_with_key_lock_on_is_bit_exact`: speed 1.0, key lock on → output equals the source samples.
  - `Scratch_provider_unity_after_an_excursion_is_bit_exact` (audit recommendation 3): key lock off, 1.02 for one
    buffer, then 1.0 → from the next buffer, output equals source frames at the (now whole-frame) position.
  - `Toggling_key_lock_does_not_click`: 100 Hz sine at 1.05, toggle every 4 buffers for 40 buffers →
    max |out[i] - out[i-1]| <= 0.05 (a natural step is about 0.0065).
  - `Outside_the_key_lock_range_plays_vinyl`: speeds -1.0, 0.3 and 3.0 with key lock on → output identical to key
    lock off; crossing 2.0 ↔ 1.9 obeys the same 0.05 step bound.
  - `Seek_while_stretched_plays_from_the_target`: stretched at 1.05, `Seek` to frame 96000 of a ramp-coded source
    (sample = frame index / FrameCount) → after the 256-frame fade, output values sit within ±0.01 of frames 96000+.
  - `End_of_track_while_stretched_ends_the_stream`: start 100 frames from the end at 1.05 → a short read, then 0 and
    `EndOfStreamReached` raised.
  - Stems only: `Stem_gains_apply_while_stretched` (drums stem = 1000 Hz, vocals = 1500 Hz, vocals gain 0 → no
    1500 Hz energy: Goertzel at 1500 below 1 % of 1000), `Loop_wrap_while_stretched_is_continuous` (100 Hz sine,
    loop of 12345 frames, 1.05, 5 wraps → step bound 0.05, position stays inside the loop).
  - `Key_locked_read_allocates_nothing` (AllocationWindows) and `Four_stems_stretched_cost_under_5_percent`:
    10 s at 1.08 with four stems renders in under 500 ms of wall time.
  - `KeyLockDeckTests` (real `Deck` through `TestDeckFactory`): `Deck_starts_key_locked`;
    `Scratch_bypasses_key_lock_and_release_restores_it` (spy provider or the provider's observable mode: during
    `ScratchRate` the provider gets `SetKeyLock(false)`, after `EndScratch` `SetKeyLock(true)`);
    `StemSwitch_keeps_key_lock_and_speed` (key lock on, tempo 1.05, `SwitchToStemMode` → new provider got
    `SetSpeed(1.05)` and `SetKeyLock(true)`).
  - `KeyLockOptionsRegistrationTests`: `SholtoOptions.KeyLock.Value` equals a fresh `KeyLockOptions`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.App.Audio.Tests --filter "FullyQualifiedName~KeyLock"`, expect FAIL.
- [ ] **Step 3: Implement the providers.** Each provider gets one `IKeyLockStretcher` from the factory and its
  `MinSpeed`/`MaxSpeed`. Per buffer, after taking the pending seek and the speed snapshot:

```text
stretched = keyLock && !(startSpeed == 1 && speed == 1) && inRange(startSpeed) && inRange(speed)
if a seek was taken, or stretched != _lastStretched: stretcher.Reset(); arm the existing 256-frame fade; _lastStretched = stretched
if stretched: written = stretcher.Render(grainSource, buffer, ref srcFrame, startSpeed, speed)
else: today's paths unchanged
```

  `ScratchDataProvider` also gains today's StemMix unity fast path (steady 1.0 → snap to the frame and copy).
  `StemMixGrainSource` (explicit constructor over the four stem arrays) is updated once per buffer with the four gains
  and, when the buffer starts inside the loop, the loop bounds; `ReadFrames` sums the gain-weighted stems with
  `Vector<float>` and maps a frame at or past loop-out back by whole periods. After `Render`, StemMix wraps
  `_position` by whole periods while it is at or past loop-out; the wrap crossfade tail is used only on the vinyl path.
- [ ] **Step 4: Implement the deck wiring.** `Deck`: constructor takes `IOptions<KeyLockOptions>` (via
  `DeckFactory`) and sets `_pitch.KeyLock = OnByDefault`; `_pitch.KeyLockChanged += on => { if
  (!_scratch.IsScratching) VarispeedProvider?.SetKeyLock(on); }`. `DeckScratch` gets `Func<bool> keyLock` (Deck
  passes `() => _pitch.KeyLock`): on grab `vp.SetKeyLock(false)` before `SetSpeed`; in `EndScratch`
  `SetKeyLock(_keyLock())` right after `SetSpeed`. `TrackLoading` gets `Func<bool> keyLock` (Deck passes
  `() => _pitch.KeyLock && !_scratch.IsScratching`) and calls `SetKeyLock` beside each `SetSpeed`. Register
  `KeyLockOptions` in `SholtoOptions` and build one `KeyLockStretcherFactory` in `SholtoStackFactory`; update the
  `DeckFactory` / `PlaybackProviderFactory` call sites in `BenchDeckFactory` and `TestDeckFactory`.
- [ ] **Step 5: Run the Step 2 filter plus** `dotnet test tests/Sholto.Host.Tests --filter KeyLockOptionsRegistrationTests`, expect PASS.
- [ ] **Step 6: Commit** `feat(audio): key lock in both providers; scratching stays vinyl`.

### Task 5: App state, commands, events and persistence

**Files:**
- Create: `src/Sholto.App/Decks/KeyLockCommandHandlers.cs`, `src/Sholto.App/Lifecycle/IKeyLockSettings.cs`,
  `KeyLockSettings.cs`
- Modify: `src/Sholto.App/Decks/IDeckTempoControl.cs`, `DeckTempoControl.cs`, `DeckChange.cs` (append `KeyLock` at
  the end), `DeckEventPublisher.cs`, `IDeckSession.cs`, `DeckSession.cs`; `src/Sholto.App/CommandHandlersFactory.cs`;
  `src/Sholto.App/Lifecycle/AppLifecycleFactory.cs`, `AppLifecycle.cs` (start it like `SettingsRestorer`);
  `src/Sholto.App.Settings/SettingsKeys.cs`
- Test: `tests/Sholto.App.Tests/Decks/KeyLockCommandTests.cs`, `tests/Sholto.App.Tests/Lifecycle/KeyLockSettingsTests.cs`

**Interfaces:**
- Consumes: Task 2 `SetKeyLock`, `ToggleKeyLock`, `DeckKeyLockChanged`, `IDeckTempo.KeyLock`.
- Produces:
  - `IDeckTempoControl`: `bool KeyLock { get; }`, `void SetKeyLock(bool on)`, `void ToggleKeyLock()`,
    `void RestoreKeyLock(bool on)`, `event Action<bool>? KeyLockChosen` (raised by Set/Toggle, not Restore). Each
    writes `IDeckTempo.KeyLock` and raises `Changed(DeckChange.KeyLock)` when the value changes.
  - `IDeckSession`: the same four members and the event, passed through.
  - `KeyLockCommandHandlers(IDecks decks) : ICommandHandler<SetKeyLock>, ICommandHandler<ToggleKeyLock>`.
  - `DeckEventPublisher` publishes `DeckKeyLockChanged(index, session.KeyLock)` on `DeckChange.KeyLock` and in its
    initial publish, so late subscribers (pad LED, on-screen lock) get the start state.
  - `SettingsKeys.KeyLockDeckPrefix = "key_lock_deck:"`, values `"1"` / `"0"`; absent = keep the deck's default.
  - `KeyLockSettings(ISettingsStore store, IDecks decks, IAppThread appThread, <the log factory SettingsRestorer takes> logs) : IKeyLockSettings` with
    `void Start()`: reads both keys off the app thread, applies with `RestoreKeyLock` on it, and writes the key on
    every `KeyLockChosen`. Follow `SettingsRestorer`'s backspin pattern for threading and logging.
- [ ] **Step 1: Failing tests:** `ToggleKeyLock` flips deck 1 only and publishes `DeckKeyLockChanged(0, false)`
  from the default on; `SetKeyLock(1, true)` when already on publishes nothing new; loading a track does not change
  it; stored `"0"` for deck 1 → after `Start()` deck 1 is off, deck 2 on; a user toggle writes `"0"`/`"1"`;
  `RestoreKeyLock` writes nothing.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~KeyLock"`, expect FAIL.
- [ ] **Step 3: Implement** as in Interfaces; register both commands in `CommandHandlersFactory` next to
  `CycleTempoRange`, with the same Inspect gating as `SetTempo`.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Commit** `feat: key lock state, commands and per-deck memory`.

### Task 6: FLX4 — KEY SHIFT page, pad 1 toggles Key lock

**Files:**
- Modify: `DdjFlx4Mapping.cs` (pad section, today around lines 140-165), `src/Sholto.Interface.Controller/ControllerEvent.cs`,
  `Gestures/GestureIds.cs`, `GestureRecognizer.cs`, `GestureCommandTranslator.cs`, `GestureCatalog.cs`,
  `ControllerFeedback.cs`, `src/Sholto.Interface.Faceplate.Devices/DdjFlx4/ddj-flx4.guide.json`
- Test: `tests/Sholto.Interface.Controller.Tests/KeyLockPadTests.cs`

**Interfaces:**
- Consumes: Task 2 `ToggleKeyLock`, `DeckKeyLockChanged`; Task 3's mapping file.
- Produces: `ControllerEvent.KeyShiftPad(int Deck, int Pad, bool Pressed)`; `GestureIds.PadKeyLockToggle =
  "pad.keyshift.keylock"`; guide layer `page.keyshift` (modifier `deck.padmode.sampler`).
- [ ] **Step 1: Failing tests:** NoteOn on the deck-1 pad channel at `PadKeyShiftNoteBase` → `KeyShiftPad(0, 0,
  true)`; release → nothing sent; pads 2-8 → no command; the gesture becomes `ToggleKeyLock(0, …)` with the origin
  control `deck.pad.1`; `DeckKeyLockChanged(0, true)` lights KEY SHIFT pad 1 on deck 1 and `false` darkens it;
  KEY SHIFT pads 2-8 stay dark; the guide's gesture ids and the catalogue agree (the existing Faceplate consistency test).
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.Controller.Tests --filter KeyLockPadTests`, expect FAIL.
- [ ] **Step 3: Implement.** `PaintStaticPads` keeps KEY SHIFT pads 2-8 dark; pad 1 is painted from the last
  `DeckKeyLockChanged`. Guide text: `deck.pad.1` gets a `page.keyshift` gesture: "Turns Key lock on or off for this
  deck. With Key lock on, moving the tempo keeps the track in its key. The pad is lit while Key lock is on.";
  `padmode.sampler.press` result: replace "which Sholto leaves dark: its pads do nothing" with "where pad 1 turns Key
  lock on and off; the other pads do nothing".
- [ ] **Step 4: Run the filter and** `dotnet test tests/Sholto.Interface.Faceplate.Tests`, expect PASS.
- [ ] **Step 5: Commit** `feat(flx4): KEY SHIFT pad 1 toggles key lock`.

### Task 7: Keyboard K and the on-screen lock

**Files:**
- Create: `src/Sholto.Interface.MainUI/Themes/KeyLockIcons.axaml` (merge it where `SyncIcons.axaml` is merged),
  `pictures/key-lock.webp`
- Modify: `src/Sholto.Interface.Keyboard/KeyboardGestureIds.cs`, `KeyboardGestureRecognizer.cs` and the file that turns
  keyboard gestures into commands; `src/Sholto.Interface.MainUI/Views/DeckView.axaml` (+ `.axaml.cs` if a handler is
  needed), `ViewModels/DeckViewModel.cs`; `tools/Sholto.Interface.MainUI.Harness/DocScreenshots/scenarios.py`, `compose.py`
- Test: `tests/Sholto.Interface.Keyboard.Tests/KeyLockKeyTests.cs`, `tests/Sholto.Interface.MainUI.Tests/DeckViewModelKeyLockTests.cs`

**Interfaces:**
- Consumes: Task 2 `ToggleKeyLock`, `DeckKeyLockChanged`.
- Produces: `KeyboardGestureIds.KeyLockToggle = "keylock.toggle"` (`K` deck 1, `Shift + K` deck 2, control name
  `key.k`); `DeckViewModel.KeyLockOn` (bool); guide target id `deck.keylock`; theme geometries `KeyLockOnGlyph`
  (closed padlock, 24x24, filled) and `KeyLockOffGlyph` (open padlock).
- [ ] **Step 1: Failing tests:** `K` → `ToggleKeyLock(0)`, `Shift + K` → `ToggleKeyLock(1)`, `Ctrl + K` → nothing;
  `DeckViewModel.KeyLockOn` follows `DeckKeyLockChanged` for its own deck only; the lock's click sends
  `ToggleKeyLock(deck)` with origin control `deck.keylock`.
- [ ] **Step 2: Run** both test classes, expect FAIL.
- [ ] **Step 3: Implement.** In `DeckView.axaml` put the lock to the right of the Camelot key chip (wrap the chip and
  the lock in a horizontal `StackPanel`, spacing 6); the lock is visible whenever a track is loaded, even before the
  key lands. On: `KeyLockOnGlyph` in `SholtoAccent`; off: `KeyLockOffGlyph` in `SholtoTextMuted`. Tooltip
  "Key lock: on" / "Key lock: off". Same height as the key chip. No colour literals. Check `K` is not taken by
  `MainWindow`'s own key handling.
- [ ] **Step 4: Screenshot.** Add a `key-lock` scenario (demo library, a key-locked deck and an unlocked one), run
  `capture.sh`, save `pictures/key-lock.webp` at 2x cropped to the key chip and lock; look at it.
- [ ] **Step 5: Run the Step 2 tests, expect PASS.**
- [ ] **Step 6: Commit** `feat(ui): key lock button and K / Shift+K`.

### Task 8: End-to-end measured render (pitch stays put at ±8 %)

**Files:**
- Create: `tests/Sholto.Interface.Bench.Tests/Headless/HeadlessKeyLockRenderTests.cs`
- Modify: `tests/Sholto.Interface.Bench.Tests/Sholto.Interface.Bench.Tests.csproj` (reference `Sholto.TestSupport` for `PitchMeter`)

**Interfaces:**
- Consumes: everything above through the real command path; `ToneFixture`, `ScenarioFactory`, `RenderedWav` as
  `HeadlessScratchRenderTests` uses them.
- [ ] **Step 1: Write the tests.** A **44.1 kHz** 1000 Hz `ToneFixture`, 10 s (48 kHz would take the streaming path,
  README finding 7). Scenario: load deck 1, gesture `CycleTempoRange` once (±10 %), gesture `TempoMoved` 0.9
  (→ 1.08x), wait 3 s.
  - `Key_lock_on_by_default_keeps_1000_Hz_at_plus_8_percent`: dominant Hz over 1.5-2.5 s within 1000 ± 2.
  - `Key_lock_off_plays_1080_Hz`: same plus a `midi` action pressing KEY SHIFT pad 1 on deck 1 before the tempo
    move → 1080 ± 2 Hz.
  - `Minus_8_percent`: `TempoMoved` 0.1 (→ 0.92x) → 1000 ± 2 on, 920 ± 2 off.
  - `Playhead_runs_at_1_08`: the deck position the headless session reports (as `CoreSnapshot` does) advanced
    1.08 × the rendered seconds within 10 ms. If the session exposes no position, leave this one out: Task 4 pins it.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.Bench.Tests --filter HeadlessKeyLockRenderTests`, expect PASS
  (everything it exercises is merged). If one fails, report the measured numbers back rather than loosening the bounds.
- [ ] **Step 3: Commit** `test: key lock end-to-end pitch and tempo render`.

### Task 9: Docs, changelog, README (final wave)

**Files:** `CHANGELOG.md`, `docs/features.md`, `docs/README.md`, `docs/deck.md`, `README.md`

- [ ] **Step 1:** `CHANGELOG.md` › `## Unreleased` › `### New`: "**Key lock.** Change the tempo and the track keeps its
  key, so a vocal sped up 8 % no longer sounds higher, and the key colours in search stay true. It is on for both decks
  from the start: turn it off with the lock beside the key, **K** / **Shift + K**, or on the FLX4 with SHIFT + SAMPLER
  then pad 1. Scratches and backspins still sound like vinyl." Under `### Fixed`: "**The tempo fader's centre click
  now plays at exactly the track's own speed** (it ran 0.05 % fast)."
- [ ] **Step 2:** `docs/features.md`: a Key lock bullet in "Playing and mixing"; the SAMPLER / KEY SHIFT bullet in "Your
  DDJ-FLX4"; **K** / **Shift + K** in "Keyboard". `docs/README.md` keyboard table: a K row. `docs/deck.md`: a short
  Key lock paragraph with `pictures/key-lock.webp` and a one-line caption. `README.md`: add "key lock" only if the
  landing page already lists deck features such as sync; otherwise leave it.
- [ ] **Step 3:** Run `dotnet test Sholto.slnx` once (doc-only change, but this is the wave's gate); counts in the commit body.
- [ ] **Step 4: Commit** `docs: key lock`, merge into `develop`.

## Checks that need the maintainer's decks

See [README.md › Deck checks](README.md#deck-checks-for-the-maintainer-after-the-last-wave): KEY SHIFT notes and LED, ears at
±8 %, 5-minute sync, scratch hand-back, centre detent, timing card, stem loops.
