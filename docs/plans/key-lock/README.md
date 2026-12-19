# Key lock: decisions, research and findings

Branch `docs/key-lock-plan`. Planning only: nothing under `src/` or `tests/` changes on this branch.
The implementation plan is [plan.md](plan.md). Read for this: `~/.claude/plans/sholto-audio-audit.md` (F2, F6, F8,
recommendations 3-4), `~/.claude/plans/sholto-feature-gaps.md` (keylock row), and on `origin/develop` @ `18f35ab5`:
`Sholto.App.Audio` (`Deck`, `DeckTempo`, `DeckScratch`, `TrackLoading`, `ScratchDataProvider`,
`StemMixDataProvider`, `PlaybackProviderFactory`), `Sholto.App` (`DeckTempoControl`, `DeckSession`,
`DeckEventPublisher`, `MagnetSnap`, `ScratchEngine`, `Platter`, `FitScorer`), the FLX4 mapping, gesture layer,
`ControllerFeedback`, the guide JSON, the keyboard recognizer, `DeckView.axaml`, the Bench scenario runner, and the
decompiled SoundFlow 1.4.1 `WsolaTimeStretcher`. A claim marked "by reading" has not been checked by running it.

**Name:** "Key lock" everywhere a person reads it (UI, tooltips, guide, docs, changelog). Code uses `KeyLock`.

## What it is

Today a deck is a record player: the tempo fader changes speed and pitch together (`IDeckTempo` says so in its doc
comment). With Key lock on, the tempo fader (and BEAT SYNC, Magnalock and the half/double BPM click) change the speed
only; the track stays in its key. Scratching, backspins and brakes still sound like vinyl.

## Decisions (taken; redirect if wrong)

| Question | Decision |
|---|---|
| Method | In-house random-access WSOLA, managed C# |
| Where it runs | Inside both in-memory providers, once per deck |
| Stems | Stretch the gain-weighted stem sum once |
| Default | On, both decks; remembered per deck |
| Scratch / backspin / brake | Bypassed: vinyl, as every DJ app does |
| On-screen control | Lock button beside the key chip |
| FLX4 control | SHIFT + SAMPLER (KEY SHIFT page), pad 1 |
| Keyboard | **K** / **Shift + K** (Deck 1 / Deck 2) |
| Audit fixes in scope | Tempo centre snap; Scratch provider unity path |
| Audit fix out of scope | Polyphase sinc varispeed (own plan) |

### Method: why random-access WSOLA in C#

| Option | Licence | Verdict |
|---|---|---|
| Rubber Band (P/Invoke) | GPL-2.0-or-later, or paid | Rejected: breaks the commercial licence |
| SoundTouch (P/Invoke) | LGPL-2.1 | Rejected: native builds, FIFO latency |
| SoundFlow `WsolaTimeStretcher` | MIT (already shipped) | Rejected: integer hop drifts |
| Signalsmith Stretch / Bungee | MIT / MPL-2.0 | Later, behind the same interface |
| ⭐ Own random-access WSOLA | Ours (GPL + commercial) | Chosen |

- **Licence.** Sholto is GPL-3.0-or-later *and* sold under a commercial licence (`docs/license.md`; contributions are
  taken under Apache-2.0 precisely so both stay possible). Rubber Band is GPL-2.0-or-later, so linking it would make every
  commercial licence also need a paid Rubber Band licence. SoundTouch's LGPL allows it only as a separately replaceable
  shared library, which means building and shipping `libSoundTouch` for linux-x64 and win-x64.
- **Packaging.** Sholto ships as a self-contained single-file build for Linux and Windows. Managed code needs no native
  build, no per-OS binary and no new entry in `docs/install.md` / `SetupOptions`.
- **Sync accuracy.** SoundFlow's own WSOLA (decompiled `WsolaTimeStretcher.SetSpeed`) rounds the analysis hop to whole
  frames: `round(hop × speed)`. With its hop of a few hundred frames that is a tempo error of up to ~0.1 %, i.e. a
  synced deck drifts about 1 beat every 2-3 minutes at 128 BPM. FIFO stretchers (SoundTouch, Rubber Band, Signalsmith)
  also add 20-100 ms of latency that the playhead, the phase meter and Magnalock would all have to compensate.
- **Random access is free here.** Both providers hold the whole track in memory, so the stretcher can read grains at any
  position instead of streaming through a FIFO. The nominal playhead advances by exactly `speed` frames per output
  frame (a `double`, as today), and each grain is read starting near it. Result: zero added latency, zero drift,
  `Position` means exactly what it means now, so sync, Magnalock, the phase meter, loops and the waveform need no change.
- **Quality.** Grains are copied at whole-frame positions at 1x, so a key-locked deck never runs the 2-point linear
  interpolator: the audit's high-frequency loss (F2: -1.7 dB at 10 kHz, images 18-30 dB down at the FLX4 detent) does not
  apply to it. WSOLA's own artefact is occasional flamming on sharp transients and a slight roughness on sustained
  chords; at DJ ratios (±6-10 %) it is the same class as Mixxx's SoundTouch engine. If the maintainer's ears say it is not
  good enough, Signalsmith Stretch (MIT) or Bungee (MPL-2.0, file-level copyleft, compatible with both licences) can be
  dropped in behind `IKeyLockStretcher` later, at the cost of native builds and latency compensation.
- **Cost.** Per deck about 2 M multiply-adds per second for the similarity search plus one stereo grain copy (four for
  stems): estimated well under 1 % of one core (the audit measured the whole callback at 0.6 % of its deadline). Checked
  by a test (plan Task 4) and on the system report's timing card (deck check 6).

### Default: on

- **Sholto's own key-fit search assumes it.** `FitScorer` scores the analysed key of each track against the other
  deck's analysed key and never looks at playback speed (by reading, `src/Sholto.App/Glance/FitScorer.cs:21-48`). With
  vinyl mode a deck at +8 % plays about 1.3 semitones sharp, so a "green" harmonic match can clash. With Key lock on, the
  key chip and the fit colours are true whenever the deck is not being scratched.
- **Beginners sync.** The FLX4 is a first controller; BEAT SYNC and Magnalock retune tempo for the DJ, and a DJ who did
  not move the fader should not hear the vocal shift.
- **Nothing is lost at the centre.** With the tempo centre snap (Task 3) an untouched deck plays at exactly 1.0x and Key
  lock bypasses itself completely: bit-exact output, zero cost.
- Remembered per deck (settings keys `key_lock_deck:0` / `:1`), so turning it off once sticks.

### Behaviour rules

1. Key lock acts only while **not scratching** and the speed is within **0.5x-2.0x** (`KeyLockOptions.MinSpeed` /
   `MaxSpeed`). Outside that (a WIDE fader near its end, reverse, a parked platter) the deck plays as vinyl.
2. At **exactly 1.0x** the existing unity path plays (bit-exact), Key lock or not.
3. **Scratch, backspin, brake** go through `ScratchRate`; the deck switches the provider to vinyl on grab and back on
   release (`DeckScratch`), exactly as it already hands the speed back.
4. **Jog nudge (side ring), hot cue, CUE, beat jump, Magnalock's phase seeks** are seeks: the stretcher forgets its last
   grain and the providers' existing 256-frame declick covers the jump.
5. **Switching mode** (Key lock toggled, unity ↔ stretched, stretched ↔ vinyl) arms the same 256-frame declick and resets
   the stretcher, so no click.
6. **Sync and Magnalock** are unchanged: they read `PositionFrames` and set the tempo, and both mean what they did.
   Audible beats may sit up to ±5.3 ms (`SearchFrames` 256) from the nominal playhead; that is WSOLA's jitter, below
   the ~10 ms where a flam is heard. Deck check 3 confirms by ear.
7. **Loops (stem mode)**: grains read through the loop (a read past loop-out continues from loop-in), and the overlap-add
   crossfades the seam; the vinyl path keeps its own wrap crossfade.
8. **Stems landing mid-play** (`SwitchToStemMode`) hand the new provider the current speed *and* Key lock, as they
   already do for the speed.
9. Key lock is **not** reset by loading a track.

### Phrase transitions (planned in parallel on `docs/phrase-transitions-plan`)

- No shared mechanism: phrase transitions move the crossfader, EQ, stems and possibly tempo; Key lock only changes how a
  tempo is rendered. A tempo ramp under a transition stays in key when Key lock is on.
- Shared files are listed in [plan.md › File ownership](plan.md#file-ownership-map). Its plan.md was not yet written when
  this plan was (its worktree held only `design-v3.webp`), so the list is from that design: deck waveform overlays,
  a transition editor popup and the strip between the decks. Key lock's edits to shared files are additive (a new enum
  member at the end, a new `case`, a new registration line, a new button beside the key chip), so a merge conflict is
  a "keep both" resolution.
- The FLX4 control was chosen to avoid the HOT CUE pads and Shift + HOT CUE, which a djay-style Pre-Trigger would want.

## Findings

1. **SoundFlow's WSOLA drifts.** `WsolaTimeStretcher.SetSpeed` sets `_analysisHopFrames = round(synthesisHop × speed)`
   (decompiled SoundFlow 1.4.1). Every hop rounds, so the stretched tempo is off by up to 0.5 frame per hop. Not usable
   for a synced deck; that is why the plan builds its own.
2. **Sholto's licence rules out Rubber Band.** GPL-3.0-or-later plus a commercial licence (`NOTICE`, `docs/license.md`);
   Rubber Band is GPL-2.0-or-later with a paid alternative, so it would need a second paid licence for every commercial
   deal.
3. **Key fit ignores tempo.** `FitScorer` and the key chip use the analysed key whatever the playback speed (by reading).
   With Key lock off and the fader moved they are wrong by 12·log2(speed) semitones (±8 % ≈ ±1.3). Not fixed by this
   plan; Key lock on (the default) makes them right.
4. **The FLX4 tempo centre is not 1.0x** (audit F2, measured): MSB 64 / 127 = 0.50394 → 1.000472x at ±6 %. Until it
   snaps, an "untouched" deck would run the stretcher all the time. Task 3 maps 64 to exactly 0.5.
5. **The KEY SHIFT pad page is free and its notes are unconfirmed.** `PadModeKeyShiftNote` 0x6F and
   `PadKeyShiftNoteBase` 0x70 match Mixxx's DDJ-FLX4 values but "not yet captured on this unit"
   (`DdjFlx4Options.cs:90-115`). Mixxx's own FLX4 mapping documents no key lock control and leaves KEY SHIFT
   unimplemented (manual.mixxx.org, DDJ-FLX4 page), so there is no convention to follow. Deck check 1 confirms the notes.
6. **Side-ring nudges are seeks, not speed bends** (`Platter.cs:53-68`), and Magnalock's phase correction is a seek plus a
   continuous small tempo correction (`MagnetSnap.cs:91-103, 346`). So under Magnalock a key-locked deck sits in the
   stretched path with a speed that changes every buffer; the stretcher must take per-buffer ramps (it does: the ramp only
   moves the nominal playhead).
7. **Bench renders 48 kHz files through SoundFlow's streaming provider**, which has no varispeed at all
   (`ToneFixture` doc, `TrackLoading.LoadStreaming`), so an end-to-end tempo test must use a 44.1 kHz fixture (as
   `HeadlessScratchRenderTests` does) to reach the in-memory provider.
8. **`Sholto.App.Audio` root is a flat blob**: 111 `.cs` files in the root against 63 in five sub-folders
   (`BatchAnalysis`, `Dropouts`, `Output`, `Recording`, `Scheduling`). New stretcher code goes in a new `TimeStretch/` folder
   (namespace `Sholto.App.Audio.TimeStretch`; no type or namespace of that name exists). A folder layout for the rest is
   its own task, not this plan's.

## Deck checks for the maintainer (after the last wave)

1. FLX4: SHIFT + SAMPLER lights the KEY SHIFT page; pad 1 toggles Key lock (the on-screen lock follows) and is lit while on.
2. Ears: a vocal track at +8 % and -8 %, Key lock on vs off. Vocal stays in key with it on? Any flamming on kicks or
   warble on pads you would not play out?
3. Sync two tracks 5-8 % apart with Key lock on; let them run 5 minutes. Beats stay locked, no flam?
4. Scratch, backspin and brake with Key lock on: vinyl sound, and clean hand-back to the tempo.
5. Tempo fader in its centre detent: BPM reads the track's own, no "shifted" chip.
6. After a 30-minute set with Key lock on both decks: system report timing card, p99 and late-callback count no worse
   than before.
7. Stem mode, a 1-beat and a 4-bar loop at +6 % with Key lock on: clean loop seam.
