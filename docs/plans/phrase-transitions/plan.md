# Phrase Transitions Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or
> superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** SHIFT + PLAY (or T) queues the paused deck so it comes in on the playing deck's next phrase line, tempo- and
bar-locked (phase 1); it then blends or cuts with per-deck stem and EQ settings from a pencil editor (phase 2); every
step lands on its sample (phase 3); the docs, pictures and site follow (final wave).

**Architecture:**
- The bus gets `QueueTransition` / `TransitionChanged` (phase 1) and `ChangeTransitionSettings` /
  `TransitionSettingsChanged` (phase 2), all in `Sholto.Data/Transitions/`.
- In the App, `TransitionConductor` (frame tick, order 5) owns timing and alignment over plans kept in bars; an
  `ITransitionAutomation` owns the sound, through multiplicative stages that never write the DJ's own values (deck
  gain, EQ caps, stem caps).
- MainUI shows a chip in the sync strip, windows and countdowns on both waveforms, minimap boxes, a ride-along picture
  of the incoming deck, and a ModalShell editor. The controller maps SHIFT + PLAY and blinks PLAY; the keyboard maps T.

**Tech Stack:** .NET 10, Avalonia 11 (Avalonia.Headless + Skia in tests), xUnit, System.Text.Json; Python 3 for the
capture scripts; ffmpeg for WebP and audio measurement.

**Spec:** [README.md](README.md) in this folder (decisions, phases, desk checks, findings) and
[design-v3.webp](design-v3.webp), the approved pictures. Read both first; this plan argues from them and does not repeat
the decision table.

## Global Constraints

- **Where:** cloud builders on Linux. Windows is paused: no WinMM, no Windows paths, no Windows testing.
- **Base:** each wave starts from `develop` after the previous wave's tasks are all merged. Written against `develop`
  @ 18f35ab5.
- **Tests:** per-task red/green only, on the new tests: `dotnet test <project> --filter "FullyQualifiedName~<Class>"`.
  No suite run between steps.
- **Finishing a task** (the last step of every task, in this order):
  1. `CHANGELOG.md`, `README.md` and `docs/` are written only by tasks 11, 20, 23, 25 and 26; every other builder skips
     CLAUDE.md › "Before your final push" steps 1-2 and writes "docs: task N" in the commit body.
  2. Run `dotnet test Sholto.slnx` once; put the pass/fail counts in the commit body.
  3. Merge the latest `develop` into your branch, then merge your branch into `develop` and push (CLAUDE.md › Before
     your final push, step 4). Tasks in one wave own disjoint files (see the ownership map), so a merge conflict means
     the map was broken: stop and report instead of resolving it.
- **Code rules** (repo CLAUDE.md › Code conventions):
  - No statics beyond `const`, extension methods and what Avalonia or the language forces.
  - Constructor injection of interfaces we own. Primary constructors when the constructor only stores; an explicit one
    when it subscribes or starts work.
  - One top-level type per file; the namespace equals the project's root namespace plus the folder path.
  - Types that construct are `XFactory : IXFactory` with `Create(...)`.
- **Folders:** `src/Sholto.Data/Transitions/`, `src/Sholto.App/Transitions/`, `src/Sholto.Interface.MainUI/PhraseTransitions/`
  and `src/Sholto.Interface.MainUI/Controls/PhraseTransitions/`. Never a MainUI folder named `Transitions` (it shadows
  Avalonia's `Transitions` type). Tests mirror them: `tests/<Project>.Tests/Transitions/` or `…/PhraseTransitions/`.
- **Options:** every tunable lives in `TransitionOptions` (registered in `SholtoOptions`, defaults pinned by a test),
  read once from `IOptions<T>.Value` in a constructor, never per frame and never on the audio thread.
- **Threading:** the conductor and automation run on the app thread (frame clock); no locks. Phase 3's router code
  runs on the audio thread: no allocation, no locks, `Volatile` publication like `LoopRegion`.
- **Colour and pictures:**
  - No colour literals in code or XAML. The transition colour is the optional theme key `transition`; when a theme
    lacks it, it is the theme's `primary`. Lanes use the deck colours (`SholtoLoadDeck1` / `SholtoLoadDeck2`); the
    pencil uses the accent.
  - Every visible stage has its own icon shape (clock = queued, beat cells = last bar, sliders = mixing,
    slashed circle = refused); words only in tooltips.
- **Inspect:** every new command handler is registered through the Inspect-gated registry in `InputStackFactory`.
- **Leave alone:** `MarkerLink` / `TransitionType` in Storage, `Controls/Modal/ModalShell.*`, and the existing
  magnet behaviour (`MagnetSnap` is used, not changed).
- **Commits:** identity `freedomfirst26`, no co-author trailer; subjects `feat(transitions): …`, `test(transitions): …`,
  `docs(transitions): …`.
- **Pictures:** harness captures use the demo library only; look at every image before committing it.
- **graphify:** when its MCP tools are available, call `query_graph` before the first grep (CLAUDE.md › graphify). Cloud
  sessions do not have them; grep as usual.

## Review Focus

1. **A press inside the last 4 beats before a line** must go to the line after, never land a beat or a bar late (the
   djay 6 fault). Pinned in task 4 (`Exit_skips_a_line_closer_than_four_beats`) and task 9
   (`Early_press_goes_to_the_line_after`).
2. **The incoming deck locks one whole bar off.** The magnet aligns bar phase only (`BarPhaseError` wraps at ±½ bar).
   Pinned in task 9 (`A_whole_bar_offset_is_corrected_before_the_line`).
3. **The outgoing deck jumps (beat jump, hot cue, grid nudge) while queued.** The exit moves to the next valid line
   instead of firing at once or never. Pinned in task 9 (`An_outgoing_jump_moves_the_exit_to_a_valid_line`).
4. **The DJ raises the incoming channel fader while queued**, which is preparation: the incoming deck stays silent in
   pre-roll (task 9, `Raising_the_incoming_fader_in_pre_roll_keeps_it_silent`) and the blend is not released (task 18,
   `Raising_the_incoming_fader_before_the_line_keeps_the_blend`).
5. **The magnet's lock breaks mid-transition** and its centre-zone snap could seek the outgoing (audible) deck. The
   conductor re-syncs the incoming deck on the same frame. Pinned in task 9
   (`A_broken_lock_never_moves_the_outgoing_deck`).

---

## Waves and parallelism

| Wave | Tasks | Parallel | Gate before it starts |
|---|---|---|---|
| 0 | 1-2 | 2 | none |
| 1 | 3-8 | 6 | wave 0 merged |
| 2 | 9-10 | 2 | wave 1 merged |
| 3 | 11 | 1 | wave 2 merged |
| 4 | 12 | 1 | wave 3 merged and D1 passed |
| 5 | 13-17 | 5 | wave 4 merged |
| 6 | 18-19 | 2 | wave 5 merged |
| 7 | 20 | 1 | wave 6 merged |
| 8 | 21-22 | 2 | wave 7 merged and D2 passed |
| 9 | 23 | 1 | wave 8 merged |
| 10 | 24 | 1 | wave 9 merged and D3 passed |
| 11 | 25-26 | 2 | wave 10 merged; D4's assets on `develop` (task 26 only) |

Phase 1 = waves 0-3, phase 2 = 4-7, phase 3 = 8-9, docs = 10-11 (the final wave). Each phase ships on its own: a
release cut after wave 3 or wave 7 is complete for what it carries. Desk checks D0-D5 are in README §6; D0 (capture the
SHIFT + PLAY note) can happen any time before D1.

## File ownership map

New files belong to the task whose Files block creates them. Existing files, and files created earlier but edited
later, with the only task allowed to edit each:

| File | Wave | Task |
|---|---|---|
| `src/Sholto.Host/SholtoOptions.cs` | 0 | 1 |
| `MainUI/Theming/{SholtoTheme,SholtoThemeLoader,SholtoThemeFactory,ThemeBrushesFactory}.cs` | 0 | 2 |
| `MainUI/Theming/{WaveformPalette,MinimapPalette}.cs` and their palette factories | 0 | 2 |
| `MainUI/App.axaml` | 0 | 2 |
| `src/Sholto.App/Decks/{IDeckGain,DeckGain,IDeckSession,DeckSession}.cs` | 1 | 3 |
| `tests/Sholto.App.Tests/Decks/DeckGainTests.cs` | 1 | 3 |
| `Controller.Mappings/DdjFlx4/DdjFlx4Mapping.cs` | 1 | 5 |
| `Controller/{ControllerEvent,ControllerFeedback}.cs` | 1 | 5 |
| `Controller/Gestures/{GestureIds,GestureCatalog,GestureRecognizer,GestureCommandTranslator}.cs` | 1 | 5 |
| `Faceplate.Devices/DdjFlx4/ddj-flx4.guide.json` | 1 | 5 |
| `tools/…Bench/Controller/ScenarioGestureFactory.cs` | 1 | 5 |
| `Keyboard/{KeyboardGestureIds,KeyboardGestureRecognizer,KeyboardCommandTranslator}.cs` | 1 | 6 |
| `MainUI/Controls/{WaveformControl,MinimapControl}.cs` | 1 | 7 |
| `src/Sholto.App/Performance/{IPerformanceFactory,PerformanceFactory,PerformanceStack}.cs` | 2 | 9 |
| `src/Sholto.Host/{InputStackFactory,SholtoStartup}.cs` | 2 | 9 |
| `tools/…Bench/Headless/HeadlessInputStackFactory.cs`, `tools/…Bench/Controller/GestureHost.cs` | 2 | 9 |
| `tests/Sholto.App.Tests/Transitions/TransitionSim.cs` | 2 | 9 |
| `MainUI/ViewModels/{DeckViewModel,DeckViewModelFactory,MainViewModel,MainViewModelFactory}.cs` | 2 | 10 |
| `MainUI/Views/{DeckView,MainWindow}.axaml` | 2 | 10 |
| `src/Sholto.Host/LiveEntities.cs`, `tools/…Harness/Ui/BenchAppFactory.cs` | 2 | 10 |
| MainUI test rigs building those factories | 2 | 10 |
| `tools/…Harness/Ui/UiScenarioDriver.cs`, `tools/…Harness/State/UiStateSnapshot.cs` | 3 | 11 |
| `CHANGELOG.md`, `docs/features.md`, `docs/README.md` | 3 | 11 |
| `src/Sholto.App/Transitions/TransitionOptions.cs` and its defaults test | 4 | 12 |
| `App.Audio/{IDeckEffects,DeckMixer,IStemControl,StemControl,Deck,DeckPorts}.cs` | 5 | 13 |
| `tests/Sholto.TestSupport/{RememberingEffects,SpyStemControl,ScriptedPorts}.cs` | 5 | 13 |
| `MainUI/PhraseTransitions/{*TransitionChip*,*TransitionWindowFactory}.cs`, `Views/TransitionChip.axaml` | 5 | 17 |
| `MainUI/Controls/PhraseTransitions/*`, `Controls/WaveformControl.cs`, `ViewModels/DeckViewModel.cs` | 5 | 17 |
| `src/Sholto.App/Transitions/{TransitionConductor,GateAutomation}.cs`, `TransitionSim.cs` | 6 | 18 |
| `src/Sholto.App/Performance/{IPerformanceFactory,PerformanceFactory,PerformanceStack}.cs` | 6 | 18 |
| `src/Sholto.Host/InputStackFactory.cs`, `tools/…Bench/Headless/HeadlessInputStackFactory.cs` | 6 | 18 |
| `MainUI/ViewModels/{MainViewModel,MainViewModelFactory}.cs`, `MainUI/Views/MainWindow.axaml` | 6 | 19 |
| `src/Sholto.Host/LiveEntities.cs`, `tools/…Harness/Ui/{BenchAppFactory,UiScenarioDriver}.cs` | 6 | 19 |
| `tests/Sholto.Interface.MainUI.Tests/TestMainViewModelFactory.cs` | 6 | 19 |
| `tools/…Harness/State/UiStateSnapshot.cs`, `CHANGELOG.md`, `docs/features.md` | 7 | 20 |
| `App.Audio/{IMixSource,IDeckMixer,DeckMixer,Deck,CueOutputRouter,StemMixDataProvider}.cs` | 8 | 21 |
| `src/Sholto.App/Decks/{IDeckGain,DeckGain,IDeckSession,DeckSession}.cs` | 8 | 21 |
| `tools/…Bench/Headless/HeadlessScenarioDriver.cs`, `tools/…Bench/Scenario/ScenarioRunner.cs` | 8 | 22 |
| `src/Sholto.App/Transitions/{ITransitionAutomation,BlendCutAutomation,IDeckAutomation,DeckAutomation}.cs` | 9 | 23 |
| `src/Sholto.App/Transitions/{TransitionConductor,TransitionOptions}.cs`, their tests | 9 | 23 |
| `tools/…Harness/DocScreenshots/{scenarios,compose}.py`, `tools/…Harness/SiteCaptures/{scenarios,encode}.py` | 10 | 24 |
| `README.md`, `docs/{deck,features,README}.md`, `CHANGELOG.md` | 11 | 25 |
| `site/index.html` | 11 | 26 |

`MainUI` = `src/Sholto.Interface.MainUI`, `Controller…` / `Keyboard` / `Faceplate.Devices` = `src/Sholto.Interface.…`,
`App.Audio` = `src/Sholto.App.Audio`, `tools/…Bench` = `tools/Sholto.Interface.Bench`, `tools/…Harness` =
`tools/Sholto.Interface.MainUI.Harness`.

---
## Phase 1: phrase-queued start (waves 0-3)

### Task 1: Phase-1 messages and options

**Files:**
- Create: `src/Sholto.Data/Transitions/{TransitionStage,TransitionRefusal,QueueTransition,TransitionChanged}.cs`
- Create: `src/Sholto.App/Transitions/TransitionOptions.cs`
- Modify: `src/Sholto.Host/SholtoOptions.cs` (property + `Options.Create(new TransitionOptions())` beside `VocalClash`)
- Test: `tests/Sholto.App.Tests/Transitions/TransitionOptionsDefaultsTests.cs`,
  `tests/Sholto.Data.Tests/Transitions/TransitionChangedTests.cs`

**Interfaces:**
- Consumes: `ICommand`, `IStateEvent`, `Origin` (`Sholto.Data`).
- Produces:
  ```csharp
  namespace Sholto.Data.Transitions;
  public enum TransitionStage { Idle, Armed, PreRoll, Running, Done, Cancelled, Refused }
  public enum TransitionRefusal { None, NotLoaded, NoAnalysis, OtherNotPlaying, AlreadyPlaying, NoPhrases, TempoOutOfReach }
  public readonly record struct QueueTransition(int ToDeck, Origin Origin) : ICommand;   // queue, or cancel when queued
  public readonly record struct TransitionChanged(
      TransitionStage Stage, int FromDeck, int ToDeck, int FromBar, int ToBar, int LengthBars,
      int BarsToGo, int BeatsToGo, bool FlashOn, TransitionRefusal Why) : IStateEvent { public int Slot => 0; }

  namespace Sholto.App.Transitions;
  public sealed class TransitionOptions
  {
      public int PreRollBars { get; set; } = 2;            // incoming starts silently this many bars early
      public double MinLeadBeats { get; set; } = 4;        // a line closer than this goes to the next one
      public double EntrySnapBeats { get; set; } = 1;      // a cue this close before a line snaps forward to it
      public double BarCheckToleranceBars { get; set; } = 0.5;
      public double TempoReachFraction { get; set; } = 0.01;   // 2 x MagnetismOptions.HoldNudgeCap
      public double ArmedBlinkBeats { get; set; } = 1;
      public double PreRollBlinkBeats { get; set; } = 0.5;
      public double RefusedHoldSec { get; set; } = 2;
  }
  ```
  Field meanings, documented on `TransitionChanged`: `FromBar` is the outgoing deck's line, `ToBar` the incoming bar
  that lands on it; `BarsToGo` is `ceil(FromBar - outgoing bar)` while Armed/PreRoll and the bars left in the window
  while Running; `BeatsToGo` is the beats left when `BarsToGo == 1`, else 0; Idle carries decks `-1`.

- [ ] **Step 1: Write the failing tests.** `TransitionOptionsDefaultsTests.Defaults_are_pinned` asserts every value
  above. `TransitionChangedTests.Slot_is_zero` asserts `new TransitionChanged(...).Slot == 0`.
- [ ] **Step 2: Run, expect FAIL** (types missing): `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~TransitionOptionsDefaultsTests"`
  and `dotnet test tests/Sholto.Data.Tests --filter "FullyQualifiedName~TransitionChangedTests"`.
- [ ] **Step 3: Add the types and the `SholtoOptions` registration.**
- [ ] **Step 4: Run both, expect PASS.**
- [ ] **Step 5: Finish** (Global Constraints) with `feat(transitions): phase-1 messages and options`.

### Task 2: Transition colour and icons

**Files:**
- Modify: `src/Sholto.Interface.MainUI/Theming/{SholtoTheme,SholtoThemeLoader,SholtoThemeFactory,ThemeBrushesFactory}.cs`
  (new optional key `transition`; update the loader's schema doc comment),
  `Theming/{WaveformPalette,MinimapPalette}.cs` and their palette factories, `App.axaml` (merge the icons)
- Create: `src/Sholto.Interface.MainUI/Themes/TransitionIcons.axaml`
- Test: `tests/Sholto.Interface.MainUI.Tests/PhraseTransitions/{TransitionColourTests,TransitionIconsTests}.cs`

**Interfaces:**
- Produces: the brush resource `SholtoTransition`; `WaveformPalette.Transition` and `MinimapPalette.Transition`
  (`Color`); geometry resources `TransitionClockIcon`, `TransitionMixIcon`, `TransitionPencilIcon`,
  `TransitionBlendIcon`, `TransitionCutIcon`, `TransitionRefusedIcon` (shapes as in design-v3.webp: clock face,
  two crossing sliders, pencil, crossing ramps, a vertical split, a slashed circle).
- No entry in `defaults.json`: a missing `transition` is derived from the theme's `primary` (CLAUDE.md › Colours).

- [ ] **Step 1: Write the failing tests.**
  `TransitionColourTests.Missing_key_follows_primary`: Classic (no key) → `theme.Transition == theme.Primary` (`#00FFCC`).
  `TransitionColourTests.Key_overrides_primary`: a theme JSON with `"transition": "#112233"` → that colour, and
  `WaveformPalette.Transition` / `MinimapPalette.Transition` / brush `SholtoTransition` all carry it.
  `TransitionIconsTests.Every_icon_resolves`: each of the six keys resolves to a `Geometry` from the app resources
  (copy the setup of the existing tour-icon test, if any, else `AvaloniaTestApp`).
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~PhraseTransitions"`.
- [ ] **Step 3: Implement.** Geometry only in the icon file (no colours), like `Themes/TourIcons.axaml`.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): transition colour and icons`.

### Task 3: Automation gain on the deck

**Files:**
- Modify: `src/Sholto.App/Decks/{IDeckGain,DeckGain,IDeckSession,DeckSession}.cs`
- Test: `tests/Sholto.App.Tests/Decks/DeckGainTests.cs` (add cases)

**Interfaces:**
- Produces: `double AutomationGain { get; set; }` on `IDeckGain` and `IDeckSession` (0..1, default 1). `DeckGain`
  applies `mixer.Volume = channel x crossfade x automation`. `EffectiveGain`, `IsMuted` and `ChannelGain` keep
  meaning the DJ's own mix, and setting `AutomationGain` raises no `Changed` (the DJ's mix did not change).

- [ ] **Step 1: Write the failing tests** in `DeckGainTests`, with its existing fake mixer:
  `Automation_gain_defaults_to_one`; `Automation_gain_multiplies_the_mixer_volume` (channel 0.8, crossfade 1,
  automation 0.5 → `mixer.Volume == 0.4f`); `Automation_gain_leaves_effective_gain_alone` (`EffectiveGain == 0.8`);
  `Setting_automation_gain_raises_no_change`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~DeckGainTests"`.
- [ ] **Step 3: Implement**; `DeckSession` forwards to its `DeckGain` like `ChannelGain`.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): automation gain stage`.

### Task 4: The plan: where it leaves and where it lands

**Files:**
- Create in `src/Sholto.App/Transitions/`: `TransitionPlan.cs`, `TransitionPlanOutcome.cs`, `IDeckBars.cs`, `DeckBars.cs`,
  `IPhraseLines.cs`, `PhraseLines.cs`, `ITransitionPlanFactory.cs`, `TransitionPlanFactory.cs`
- Create: `tests/Sholto.App.Tests/Transitions/TransitionSim.cs` (two `DeckSessionRig` decks with a grid, a
  `SettableFrameClock`, as `Performance/MagnetSim.cs` builds them)
- Test: `tests/Sholto.App.Tests/Transitions/{TransitionPlanFactoryTests,PhraseLinesTests}.cs`

**Interfaces:**
- Consumes: `IDecks`, `IDeckSession.{IsLoaded,HasAnalysis,IsPlaying,PlaybackSeconds,SectionGrid,PhraseGrid}`,
  `TransitionOptions` (task 1).
- Produces:
  ```csharp
  public sealed record TransitionPlan(int FromDeck, int ToDeck, int FromBar, int ToBar);
  public readonly record struct TransitionPlanOutcome(TransitionPlan? Plan, TransitionRefusal Why);
  public interface IDeckBars
  {
      double Bar(int deck);                   // (PlaybackSeconds - FirstDownbeatSec) / BarPeriodSec, read fresh each call
      double Seconds(int deck, double bar);   // FirstDownbeatSec + bar * BarPeriodSec
      int BeatsPerBar(int deck);
  }
  public interface IPhraseLines
  {
      int? NextLine(int deck, double fromBar, double minLeadBars);   // first line b >= fromBar + minLeadBars, b < total bars
      int? LineAtOrBefore(int deck, double bar);                    // last line b <= bar, b >= 0
  }
  public interface ITransitionPlanFactory { TransitionPlanOutcome Create(int toDeck); }   // FromDeck = 1 - toDeck
  ```
  `TransitionSim`: `TransitionSim(double bpmA = 124, double bpmB = 124, int phaseBarA = 0, int phaseBarB = 0)`, with
  `Decks`, `Bars`, `Lines`, `Clock`, `PlaceA(double bar, bool playing = true)`, `PlaceB(double bar)`,
  `Step(double ms = 16)`, `Run(double seconds)`. Deck A is deck 0, B is deck 1; phrases are 8 bars.

Create's rules, in order: either deck not loaded → `NotLoaded`; no grid (`BarPeriodSec == 0`) → `NoAnalysis`; A
paused → `OtherNotPlaying`; B playing → `AlreadyPlaying`; `FromBar = NextLine(A, Bar(A), MinLeadBeats / beatsPerBar)`,
none → `NoPhrases`; `ToBar = LineAtOrBefore(B, Bar(B) + EntrySnapBeats / beatsPerBar)`, none → B's first line
(`PhaseBar`); B's effective BPM off A's by more than `TempoReachFraction` → `TempoOutOfReach` (the conductor
tempo-matches before asking, task 9).

- [ ] **Step 1: Write the failing tests** (A and B at 124 BPM, phase bar 0 unless stated):
  `Exit_is_the_next_phrase_line` (A at bar 10.0 → `FromBar 16`);
  `Exit_skips_a_line_closer_than_four_beats` (A at 15.2 → 24, Review Focus 1);
  `Exit_four_beats_ahead_takes_that_line` (A at 15.0 → 16);
  `Entry_snaps_back_to_the_phrase_line` (B at 33.5 → `ToBar 32`);
  `Entry_a_beat_before_a_line_snaps_forward` (B at 31.8 → 32);
  `Entry_before_the_first_line_uses_the_first_line` (B phase bar 2, at bar 0.5 → 2);
  `Refuses_when_a_deck_is_empty`, `Refuses_without_a_grid`, `Refuses_when_the_other_deck_is_paused`,
  `Refuses_when_the_incoming_deck_plays`, `Refuses_past_the_last_line`, `Refuses_when_tempo_is_out_of_reach`
  (A 124, B 130 untouched), each asserting `Plan == null` and its `Why`;
  `PhraseLinesTests.Lines_follow_a_grid_nudge` (move A's `FirstDownbeatSec` by half a bar; `Bar(A)` moves by 0.5).
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~Transitions"`.
- [ ] **Step 3: Implement** the three classes (primary constructors; `TransitionPlanFactory` reads options once).
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): transition plan factory`.

### Task 5: SHIFT + PLAY on the DDJ-FLX4

**Files:**
- Modify: `src/Sholto.Interface.Controller.Mappings/DdjFlx4/DdjFlx4Mapping.cs` (`const int ShiftPlayNote = 0x47` on the
  deck channels 0x90 / 0x91, beside `PlayNote`)
- Modify: `src/Sholto.Interface.Controller/ControllerEvent.cs`, `ControllerFeedback.cs`,
  `Gestures/{GestureIds,GestureCatalog,GestureRecognizer,GestureCommandTranslator}.cs`
- Modify: `src/Sholto.Interface.Faceplate.Devices/DdjFlx4/ddj-flx4.guide.json` (an entry for `play.queue` with
  `"layer":"shift","with":["deck.shift"]`, like the other Shift entries)
- Modify: `tools/Sholto.Interface.Bench/Controller/ScenarioGestureFactory.cs` (`play.queue` in scenarios)
- Test: `tests/Sholto.Interface.Controller.Tests/{GestureRecognizerTests,GestureCommandTranslatorTests}.cs` and a new
  `ControllerFeedbackTransitionTests.cs`; the FLX4 mapping test file beside the existing `PlayNote` test

**Interfaces:**
- Consumes: `QueueTransition`, `TransitionChanged` (task 1).
- Produces: `ControllerEvent.ShiftPlayPressed(int Deck)`; `GestureIds.PlayQueue = "play.queue"` (the keyboard uses the
  same id, task 6); translator `play.queue` → `QueueTransition(deck, origin)` with the origin built as for
  `TogglePlay`.

- [ ] **Step 1: Write the failing tests:** `Shift_play_note_is_a_queue_press` (0x90 0x47 0x7F → `ShiftPlayPressed(0)`;
  0x91 → deck 1; release 0x00 → nothing); `Play_queue_sends_QueueTransition`;
  `Play_light_blinks_on_the_incoming_deck_while_queued` (Armed with `FlashOn` true then false → `SetPlayLight(ToDeck, true)`
  then `false`); `Play_light_returns_to_play_state_after_the_line` (Running/Done/Cancelled → the deck's last
  `DeckPlayStateChanged`). `GestureIdsTests` and the faceplate guide coverage test must stay green with the new id.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.Controller.Tests --filter "FullyQualifiedName~Gesture|FullyQualifiedName~ControllerFeedback|FullyQualifiedName~DdjFlx4"`.
- [ ] **Step 3: Implement.** The note value is Mixxx's and is not yet captured on the maintainer's unit (desk check D0).
- [ ] **Step 4: Run, expect PASS**, plus `dotnet test tests/Sholto.Interface.Faceplate.Tests`.
- [ ] **Step 5: Finish** with `feat(transitions): SHIFT+PLAY queues on the FLX4`.

### Task 6: T on the keyboard

**Files:**
- Modify: `src/Sholto.Interface.Keyboard/{KeyboardGestureIds,KeyboardGestureRecognizer,KeyboardCommandTranslator}.cs`
- Test: the existing recognizer and translator test files in `tests/Sholto.Interface.Keyboard.Tests/`

**Interfaces:**
- Produces: `KeyboardGestureIds.PlayQueue = "play.queue"`; **T** → deck 1 (index 0), **Shift + T** → deck 2, as P and
  Shift + P do; `play.queue` → `QueueTransition(deck, origin)`.

- [ ] **Step 1: Write the failing tests:** `T_queues_deck_one`, `Shift_T_queues_deck_two`, `Ctrl_T_is_not_a_queue`,
  `Play_queue_sends_QueueTransition`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.Keyboard.Tests --filter "FullyQualifiedName~Keyboard"`.
- [ ] **Step 3: Implement** beside the P key handling.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): T queues a transition`.

### Task 7: The window on the waveform and the box on the minimap

**Files:**
- Create in `src/Sholto.Interface.MainUI/Controls/PhraseTransitions/`: `WaveformTransitionWindow.cs`,
  `WaveformTransitionLayer.cs`, `WaveformTransitionPainter.cs`
- Modify: `src/Sholto.Interface.MainUI/Controls/WaveformControl.cs` (StyledProperty `TransitionWindow`, painted after
  the clash layer, the way `ClashSpans` is), `Controls/MinimapControl.cs` (StyledProperties `TransitionLineSec`,
  `TransitionEndSec`, drawn like the loop region)
- Test: `tests/Sholto.Interface.MainUI.Tests/PhraseTransitions/{WaveformTransitionPainterTests,MinimapTransitionTests}.cs`

**Interfaces:**
- Consumes: `WaveformPalette.Transition`, `MinimapPalette.Transition` (task 2), `TransitionStage` (task 1).
- Produces:
  ```csharp
  namespace Sholto.Interface.MainUI.Controls.PhraseTransitions;
  public sealed record WaveformTransitionWindow(
      TransitionStage Stage, double LineSec, double EndSec, int BarsToGo, int BeatsToGo, bool IsOutgoing);
  ```
  `WaveformControl.TransitionWindow` (`WaveformTransitionWindow?`); `MinimapControl.TransitionLineSec` /
  `TransitionEndSec` (`double?`).

Drawing: a line at `LineSec` in the transition colour; a tint (`WithAlpha`) from `LineSec` to `EndSec` when
`EndSec > LineSec`; the bar count beside the line while Armed/PreRoll; nothing for other stages. The minimap draws a
bracket from line to end (a line when equal).

- [ ] **Step 1: Write the failing tests** (headless render to a bitmap, as the existing waveform and minimap tests
  do): `Armed_window_draws_the_line_in_the_transition_colour` (pixel column at `LineSec` carries the colour);
  `Window_tints_from_line_to_end`; `Idle_draws_nothing` (bitmap equals the one with `null`);
  `Minimap_draws_the_bracket`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~PhraseTransitions"`.
- [ ] **Step 3: Implement**, following `WaveformClashPainter` / `WaveformClashLayer`.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): transition window on the waveforms`.

### Task 8: The countdown chip

**Files:**
- Create in `src/Sholto.Interface.MainUI/PhraseTransitions/`: `ITransitionChipViewModel.cs`,
  `TransitionChipViewModel.cs`, `TransitionChipGlyph.cs`, `ITransitionChipViewModelFactory.cs`,
  `TransitionChipViewModelFactory.cs`
- Create: `src/Sholto.Interface.MainUI/Views/TransitionChip.axaml` (+ `.axaml.cs`)
- Test: `tests/Sholto.Interface.MainUI.Tests/PhraseTransitions/{TransitionChipViewModelTests,TransitionChipXamlTests}.cs`

**Interfaces:**
- Consumes: `TransitionChanged` (task 1), icons and `SholtoTransition` (task 2).
- Produces:
  ```csharp
  public enum TransitionChipGlyph { None, Clock, BeatCells, Mix, Refused }
  public interface ITransitionChipViewModel : INotifyPropertyChanged
  {
      bool IsVisible { get; }  TransitionChipGlyph Glyph { get; }  int BarsToGo { get; }
      int BeatsToGo { get; }   bool FlashOn { get; }  string ToolTip { get; }
  }
  public interface ITransitionChipViewModelFactory { ITransitionChipViewModel Create(); }
  ```
  The factory takes the bus subscriber; the view model subscribes to `TransitionChanged`.

Glyphs: Armed/PreRoll with `BarsToGo > 1` → Clock + the bar digit; `BarsToGo == 1` → four beat cells, `BeatsToGo`
of them lit, + "1"; Running → Mix; Refused → Refused, with the refusal in plain words as the tooltip; Idle, Done,
Cancelled → hidden. The view is icon first (theme geometry, `SholtoTransition` border), the word only in the tooltip.

- [ ] **Step 1: Write the failing tests:** `Armed_shows_clock_and_bars` (8 → Clock, 8);
  `Last_bar_shows_beat_cells` (BarsToGo 1, BeatsToGo 3 → BeatCells, 3); `Running_shows_mix`;
  `Refused_names_the_reason_in_the_tooltip` (OtherNotPlaying → tooltip mentions the other deck playing);
  `Idle_done_and_cancelled_hide`; `View_renders_each_glyph` (headless, as `DeckViewStemChipXamlTests`).
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~TransitionChip"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): countdown chip`.

### Task 9: The conductor (and the phase-1 gate)

**Files:**
- Create in `src/Sholto.App/Transitions/`: `ITransitionConductor.cs`, `TransitionConductor.cs`,
  `ITransitionAutomation.cs`, `GateAutomation.cs`, `QueueTransitionCommandHandler.cs`
- Modify: `src/Sholto.App/Performance/{IPerformanceFactory,PerformanceFactory,PerformanceStack}.cs` (`Build` takes
  `IOptions<TransitionOptions>`; the stack gains `ITransitionConductor Transition`)
- Modify: `src/Sholto.Host/InputStackFactory.cs` (register `QueueTransition` through `gatedRegistry`, beside
  `SyncDeck`), `src/Sholto.Host/SholtoStartup.cs` (`Performance.Transition.Start()` after `VocalClash.Start()`)
- Modify: `tools/Sholto.Interface.Bench/Headless/HeadlessInputStackFactory.cs` (pass the options, register the
  handler), `tools/Sholto.Interface.Bench/Controller/GestureHost.cs` (start it after `Tick.Start()`)
- Modify: `tests/Sholto.App.Tests/Transitions/TransitionSim.cs` (add the magnet, jog recency and conductor)
- Test: `tests/Sholto.App.Tests/Transitions/{TransitionConductorTests,GateAutomationTests}.cs`

**Interfaces:**
- Consumes: tasks 1, 3, 4; `IMagnetSnap.{SyncTo,IsLocked}`; `IDeckSession.{TogglePlay,Transport.SeekRelative,
  IsScratching,IsScrubbing}`; `IJogRecencyReader`; the deck's tempo match (what `SyncDeck` on a paused deck uses
  today); `IFrameClock`; the event publisher.
- Produces:
  ```csharp
  public interface ITransitionConductor : IFrameTickHandler
  {
      void Start();                 // clock.Subscribe(this, Order); Order = 5
      void Toggle(int toDeck);      // QueueTransition: queue, or cancel the one queued for toDeck
      TransitionStage Stage { get; }
  }
  public interface ITransitionAutomation
  {
      int LengthBars { get; }                          // 0 for the gate: the line is the whole transition
      void Begin(TransitionPlan plan);                 // at pre-roll start: incoming silent
      bool Advance(TransitionPlan plan, double barsIn); // each frame from the line; true when finished
      void Finish(TransitionPlan plan);
      void Abort(TransitionPlan plan);                 // every automation value back to neutral
  }
  ```
  `QueueTransitionCommandHandler(ITransitionConductor)` calls `Toggle(command.ToDeck)`.
  `GateAutomation`: `Begin` sets the incoming `AutomationGain` to 0; `Advance` sets it to 1 and returns true;
  `Abort` sets 1. The outgoing deck is never touched in phase 1.

The conductor's frame, in order:
1. **Queue** (`Toggle`): same deck queued → cancel. Otherwise tempo-match B to A, ask the plan factory; a refusal
   publishes Refused, then Idle after `RefusedHoldSec`; a plan publishes Armed and remembers B's cue position.
2. **Armed:** re-plan when A's bar passes `FromBar` or drops more than a phrase before it (a jump, a hot cue, a grid
   nudge). Pre-roll starts when `Bar(A) >= FromBar - PreRollBars` and B's matching time
   `Seconds(B, ToBar - (FromBar - Bar(A)))` is ≥ 0: `automation.Begin(plan)`, seek B there, play B, then
   `magnet.SyncTo(ToDeck)` once B reports playing. If A reaches the line first, seek B to `ToBar` and play it on the
   line (late start).
3. **PreRoll and Running:** if `!magnet.IsLocked`, `SyncTo(ToDeck)` on the same frame (the magnet's own centre snap
   could otherwise seek A). In PreRoll, the whole-bar check: expected `barB = ToBar - (FromBar - Bar(A))`; when
   `|Bar(B) - expected| >= BarCheckToleranceBars`, seek B by the whole-bar difference, then skip the check until the
   seek has landed (B's position moved) or two frames pass.
4. **The line** (`Bar(A) >= FromBar`): Running; then each frame `Advance(plan, Bar(A) - FromBar)`; on true, `Finish`
   and Done.
5. **Cancel** (Armed or PreRoll): a second press, A stops or unloads, B unloads or loads another track, B played by
   hand, a jog, scratch or loop on either deck. `Abort`; if B was started, pause it and seek it back to its cue.
   Publish Cancelled.
6. Publish `TransitionChanged` only when stage, `BarsToGo`, `BeatsToGo` or `FlashOn` changes (`FlashOn` from the
   frame clock at `ArmedBlinkBeats` / `PreRollBlinkBeats`).

- [ ] **Step 1: Write the failing tests** (`TransitionSim`, both decks 124 BPM unless stated):
  `Queue_arms_and_counts_bars` (A at 10 → Armed, `FromBar 16`, `BarsToGo 6`);
  `Second_press_cancels`; `Refusal_shows_then_clears` (Refused, then Idle after 2 s);
  `Queue_matches_the_incoming_tempo` (B at 120 → effective 124 after queue);
  `Pre_roll_starts_two_bars_early_and_silent` (at A bar 14.0: B playing, B `AutomationGain == 0`, B bar within
  0.01 of `ToBar - 2`);
  `Incoming_comes_in_on_the_line` (frame after A crosses 16: gain 1, `|Bar(B) - ToBar| x BarPeriodSec <= 0.005`, Done);
  `Early_press_goes_to_the_line_after` (A at 15.2 → line 24, B starts at A bar 22, Review Focus 1);
  `A_whole_bar_offset_is_corrected_before_the_line` (seek B by +1 bar mid pre-roll → corrected before 16, Review
  Focus 2);
  `An_outgoing_jump_moves_the_exit_to_a_valid_line` (A jumps 14 → 18 while Armed → `FromBar 24`; A jumps 14 → 3 →
  `FromBar 8`, Review Focus 3);
  `Raising_the_incoming_fader_in_pre_roll_keeps_it_silent` (B `ChannelGain = 1` in pre-roll → B mixer volume stays 0,
  Review Focus 4);
  `A_broken_lock_never_moves_the_outgoing_deck` (move B's tempo fader in pre-roll → no seek recorded on A, Review
  Focus 5);
  `A_new_track_on_the_incoming_deck_cancels`, `Outgoing_stopping_cancels_and_restores_the_cue` (B paused at its
  original cue, gain 1), `A_jog_cancels`, `A_loop_cancels`;
  `Late_start_when_the_incoming_cue_is_too_early_in_the_track` (B entry bar 0, first downbeat 1 s → B starts on the
  line); `GateAutomationTests.Begin_silences_and_advance_opens`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~Transitions"`.
- [ ] **Step 3: Implement** the conductor, gate, handler and composition. Build every `PerformanceFactory.Build` caller
  (grep `.Build(` on `PerformanceFactory`: `InputStackFactory.cs:43`, `HeadlessInputStackFactory.cs:48` today).
- [ ] **Step 4: Run, expect PASS**, plus `dotnet build Sholto.slnx` for the Bench and Host callers.
- [ ] **Step 5: Finish** with `feat(transitions): phrase-queued start`.

### Task 10: The screen: windows, ride-along and the chip in place

**Files:**
- Create in `src/Sholto.Interface.MainUI/PhraseTransitions/`: `DeckBarClock.cs`, `ITransitionWindowFactory.cs`,
  `TransitionWindowFactory.cs`, `IRideAlongProjector.cs`, `RideAlongProjector.cs`
- Modify: `src/Sholto.Interface.MainUI/ViewModels/{DeckViewModel,DeckViewModelFactory,MainViewModel,MainViewModelFactory}.cs`
- Modify: `src/Sholto.Interface.MainUI/Views/DeckView.axaml` (bind `TransitionWindow`, `TransitionLineSec`,
  `TransitionEndSec`), `Views/MainWindow.axaml` (`<v:TransitionChip x:Name="TransitionChip" DataContext="{Binding TransitionChip}"/>`
  in sync-strip column 2, right-aligned)
- Modify: `src/Sholto.Host/LiveEntities.cs`, `tools/Sholto.Interface.MainUI.Harness/Ui/BenchAppFactory.cs`, and the
  test rigs that build these factories (`DeckViewModelRig`, `TrackListDragRig`, `TestMainViewModelFactory`,
  `DeckWaveformPeaksTests`, `DeckViewStemChipXamlTests`)
- Test: `tests/Sholto.Interface.MainUI.Tests/PhraseTransitions/{TransitionWindowFactoryTests,RideAlongProjectorTests,DeckViewModelTransitionTests,MainWindowTransitionChipTests}.cs`

**Interfaces:**
- Consumes: `TransitionChanged` (task 1), `WaveformTransitionWindow` and the control properties (task 7),
  `ITransitionChipViewModelFactory` (task 8), `DeckFrame`, `DeckSectionsChanged`.
- Produces:
  ```csharp
  public readonly record struct DeckBarClock(double FirstDownbeatSec, double BarPeriodSec);
  public interface ITransitionWindowFactory
  {   // null unless Armed/PreRoll/Running and deck is FromDeck or ToDeck; line = FromBar or ToBar, end = line + LengthBars
      WaveformTransitionWindow? Create(TransitionChanged t, int deck, DeckBarClock clock);
  }
  public interface IRideAlongProjector
  {   // Armed only, deck == ToDeck: the incoming time that will be under the playhead, ToBar - (FromBar - outgoing bar)
      double? Project(TransitionChanged t, int deck, double outgoingSec, DeckBarClock self, DeckBarClock outgoing);
  }
  ```
  `DeckViewModel.TransitionWindow`, `TransitionLineSec`, `TransitionEndSec`; `MainViewModel.TransitionChip`. The ride-along
  changes the incoming deck's displayed position only while it is paused and Armed; the deck's real position does
  not move until pre-roll.

- [ ] **Step 1: Write the failing tests:** `Outgoing_window_sits_on_FromBar` (clock 0.5 s + 2 s bars, FromBar 16 →
  `LineSec 32.5`); `Incoming_window_sits_on_ToBar`; `Idle_gives_no_window`; `Projects_the_incoming_bar` (outgoing at
  bar 12.5, FromBar 16, ToBar 32 → incoming bar 28.5 in seconds); `No_projection_unless_armed`;
  `Deck_view_model_follows_transition_changed`; `Incoming_deck_rides_along_while_armed` (outgoing `DeckFrame` moves →
  incoming `PlayPosition` moves); `Chip_sits_in_the_sync_strip` (MainWindow headless: control named `TransitionChip`
  is a descendant of the sync strip grid).
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~PhraseTransitions"`.
- [ ] **Step 3: Implement** and update every factory caller (grep `new DeckViewModelFactory(` and
  `new MainViewModelFactory(`).
- [ ] **Step 4: Run, expect PASS**, plus `dotnet build Sholto.slnx`.
- [ ] **Step 5: Finish** with `feat(transitions): transition on screen`.

### Task 11: Phase-1 proof and notes

**Files:**
- Modify: `tools/Sholto.Interface.MainUI.Harness/Ui/UiScenarioDriver.cs`, `tools/Sholto.Interface.MainUI.Harness/State/UiStateSnapshot.cs`
  (a `Transition` block: stage, from/to deck and bar, bars to go; per deck its fractional `Bar`)
- Create: `docs/plans/phrase-transitions/proof/phrase-transition.json` (the harness has no scenario folder; the proof
  lives beside this plan)
- Modify: `CHANGELOG.md`, `docs/features.md`, `docs/README.md`

**Interfaces:**
- Consumes: everything in waves 0-2.

- [ ] **Step 1: Write the scenario:** demo library, load decks 1 and 2, `analyse` both (made-up grid), play deck 1,
  `key T` shifted (queue deck 2), screenshot while Armed, wait past the line, `state`.
- [ ] **Step 2: Run it:** `dotnet run --project tools/Sholto.Interface.MainUI.Harness -- ui --scenario <file>`.
  Expected state: stage Done, deck 2 playing, `|deck2.Bar - expected| x BarPeriodSec <= 0.005`. Look at the screenshot:
  chip with clock and digit, a line on both waveforms. Put the numbers in the commit body.
- [ ] **Step 3: Write the notes** (phase-1 wording only: no blend, no pencil, no stems): the CHANGELOG `### New` line
  "Press SHIFT + PLAY on the deck you're bringing in (or T) and it starts on the other deck's next phrase, in time; a
  countdown in bars shows how long is left. Press again to cancel."; a `docs/features.md` bullet under Playing and
  mixing; the T / Shift + T row in `docs/README.md` › Keyboard at a glance and in features.md › Keyboard; the SHIFT +
  PLAY line in features.md › Your DDJ-FLX4.
- [ ] **Step 4: Finish** with `feat(transitions): phase-1 proof and notes`. Then desk check D1 (README §6).

---
## Phase 2: Blend, Cut and the editor (waves 4-7)

### Task 12: Phase-2 messages and options

**Files:**
- Create: `src/Sholto.Data/Transitions/{TransitionShape,TransitionDeckSettings,TransitionSettings,ChangeTransitionSettings,TransitionSettingsChanged}.cs`
- Modify: `src/Sholto.App/Transitions/TransitionOptions.cs`, `tests/Sholto.App.Tests/Transitions/TransitionOptionsDefaultsTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public enum TransitionShape { Blend, Cut }
  public readonly record struct TransitionDeckSettings(
      bool Drums, bool Vocals, bool Instrumental, double Low, double Mid, double High);   // levels are caps, 0..1
  public readonly record struct TransitionSettings(TransitionShape Shape, TransitionDeckSettings Out, TransitionDeckSettings In);
  public readonly record struct ChangeTransitionSettings(TransitionSettings Settings, Origin Origin) : ICommand;
  public readonly record struct TransitionSettingsChanged(
      TransitionSettings Current, TransitionSettings Defaults, bool Editable) : IStateEvent { public int Slot => 0; }
  ```
  New `TransitionOptions`: `LengthBars = 8`, `DefaultShape = TransitionShape.Blend`, `DefaultInLow = 0.0`,
  `ReleaseGlideBeats = 1.0`, `TouchDeadZone = 1.0 / 127`.

- [ ] **Step 1: Extend `Defaults_are_pinned`** with the five values; add `TransitionSettingsChangedTests.Slot_is_zero` in
  `tests/Sholto.Data.Tests/Transitions/`.
- [ ] **Step 2: Run, expect FAIL** (as task 1).
- [ ] **Step 3: Add the types and options.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): phase-2 messages and options`.

### Task 13: Caps in the audio path (automation only takes away)

**Files:**
- Modify: `src/Sholto.App.Audio/{IDeckEffects,DeckMixer,IStemControl,StemControl,Deck,DeckPorts}.cs` (`Deck` /
  `DeckPorts` only where they forward)
- Modify: `tests/Sholto.TestSupport/{RememberingEffects,SpyStemControl,ScriptedPorts}.cs` (record the caps)
- Test: `tests/Sholto.App.Audio.Tests/{DeckMixerEqCapTests,StemControlCapTests}.cs`

**Interfaces:**
- Produces:
  ```csharp
  // IDeckEffects
  void SetEqCap(int band, double cap);   // 0..1, 1 = no cap; band gain = knob gain x cap
  double EqPosition(int band);           // the DJ's last knob value (0..1, 0.5 flat), never the capped one
  // IStemControl
  void SetStemGroupCap(int group, double cap);   // gain = (active ? curved level : 0) x cap; 0 drums, 1 vocals, 2 instrumental
  ```
  `DeckMixer` keeps the DJ's knob and the cap per band and applies the product whenever either changes. Neither cap
  publishes an event: the DJ's knobs and stem chips keep showing the DJ's own values.

- [ ] **Step 1: Write the failing tests:** `Cap_multiplies_the_users_band_gain` (knob 0.75 → isolator gain 1.5; cap
  0.5 → 0.75); `Cap_zero_kills_the_band`; `A_knob_move_keeps_the_cap`; `EqPosition_reports_the_knob_not_the_cap`;
  `Stem_cap_multiplies_the_group_gain`; `A_muted_group_stays_silent_whatever_the_cap`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Audio.Tests --filter "FullyQualifiedName~CapTests"`.
- [ ] **Step 3: Implement**, including every `IDeckEffects` / `IStemControl` implementation (grep `: IDeckEffects`,
  `IStemControl` under src and tests).
- [ ] **Step 4: Run, expect PASS**, plus `dotnet build Sholto.slnx`.
- [ ] **Step 5: Finish** with `feat(transitions): EQ and stem caps for automation`.

### Task 14: The settings store

**Files:**
- Create in `src/Sholto.App/Transitions/`: `ITransitionSettingsFactory.cs`, `TransitionSettingsFactory.cs`,
  `ITransitionSettingsStore.cs`, `TransitionSettingsStore.cs`, `ChangeTransitionSettingsCommandHandler.cs`
- Test: `tests/Sholto.App.Tests/Transitions/TransitionSettingsStoreTests.cs`

**Interfaces:**
- Consumes: task 12.
- Produces:
  ```csharp
  public interface ITransitionSettingsFactory { TransitionSettings Create(); }   // the defaults, from options
  public interface ITransitionSettingsStore
  {
      TransitionSettings Current { get; }
      bool Editable { get; }
      void Change(TransitionSettings settings);   // ignored while locked
      void Lock();                                // the conductor calls it on the line
      void Reset();                               // Done or Cancelled: defaults again, editable
  }
  ```
  Defaults: `DefaultShape`; OUT all stems on, LOW/MID/HIGH 1; IN all stems on, LOW `DefaultInLow`, MID/HIGH 1.
  The store publishes `TransitionSettingsChanged` once when built and after every change, lock and reset.

- [ ] **Step 1: Write the failing tests:** `Defaults_are_blend_with_in_low_off`; `A_change_is_stored_and_published`;
  `A_change_while_locked_is_ignored`; `Reset_restores_the_defaults`; `Cut_keeps_the_column_values` (switching back to
  Blend finds them unchanged).
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~TransitionSettingsStoreTests"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): transition settings store`.

### Task 15: The blend steps

**Files:**
- Create in `src/Sholto.App/Transitions/`: `TransitionMix.cs`, `ITransitionLanes.cs`, `TransitionLanes.cs`
- Test: `tests/Sholto.App.Tests/Transitions/TransitionLanesTests.cs`

**Interfaces:**
- Consumes: `ICrossfadeCurve` (`Sholto.App.Dsp`, position 0..1, gain A = outgoing, gain B = incoming).
- Produces:
  ```csharp
  public readonly record struct TransitionMix(double OutGain, double InGain);
  public interface ITransitionLanes { TransitionMix Mix(TransitionShape shape, int lengthBars, double barsIn); }
  ```
  Blend: before the line (1, 0); during bar `k = floor(barsIn)`, `k < L`, curve position `p = (k + 1) / (L + 1)`;
  from `barsIn >= L` (0, 1). Cut: (1, 0) before the line, (0, 1) from it.

- [ ] **Step 1: Write the failing tests** (`EqualPowerCrossfade`, L = 8): `Blend_steps_once_per_bar` (barsIn 0.0 and
  0.99 give the same mix; 1.0 differs); `Blend_first_step_is_one_ninth` (barsIn 0.5 → the curve's gains at 1/9);
  `Blend_last_step_is_eight_ninths` (barsIn 7.5 → gains at 8/9); `Before_the_line_out_is_full`;
  `After_the_end_in_is_full`; `Cut_swaps_on_the_line`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~TransitionLanesTests"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): blend steps`.

### Task 16: The editor

**Files:**
- Create in `src/Sholto.Interface.MainUI/PhraseTransitions/`: `ITransitionEditorViewModel.cs`,
  `TransitionEditorViewModel.cs`, `TransitionColumnViewModel.cs`, `ITransitionEditorViewModelFactory.cs`,
  `TransitionEditorViewModelFactory.cs`
- Create: `src/Sholto.Interface.MainUI/Views/TransitionEditorOverlay.axaml` (+ `.axaml.cs`)
- Test: `tests/Sholto.Interface.MainUI.Tests/PhraseTransitions/{TransitionEditorViewModelTests,TransitionEditorXamlTests}.cs`

**Interfaces:**
- Consumes: `TransitionSettingsChanged`, `ChangeTransitionSettings` (task 12);
  `TransitionChanged` (decks for the title); the decks' stems state (`StemsStatus`, ready = `StemsState.Ready`); the
  modal interfaces `TourMenuViewModel` implements (`IModalContent` and its open state); icons (task 2); `RotaryKnob`.
- Produces: `ITransitionEditorViewModel : IModalContent` with `void Open()`, `IsBlend`, `IsCut`,
  `SelectBlend`, `SelectCut`, `Out` and `In` (`TransitionColumnViewModel`: `Drums`, `Vocals`, `Instrumental`, `Low`,
  `Mid`, `High`, `StemsAvailable`, `IsEnabled`); `ITransitionEditorViewModelFactory.Create()`.

Modal: eyebrow "TRANSITION", title "Deck 1 → Deck 2" (from the queued transition), width Regular,
`ModalButtons("Close", "Reset", "Apply")`. Back = Reset: load `Defaults` into the editor without sending. Confirm =
Apply: send `ChangeTransitionSettings` with the edited values, close. Cut disables both columns; a column's stem chips
are disabled until its deck's stems are ready; everything is disabled when `Editable` is false. Layout as in
design-v3.webp: Blend and Cut tiles left; OUT and IN columns right, each with VOX / INST / DRMS chips in the stem
colours and LOW / MID / HIGH knobs.

- [ ] **Step 1: Write the failing tests:** `Opens_with_the_current_settings`; `Apply_sends_ChangeTransitionSettings`;
  `Reset_loads_the_defaults_without_sending`; `Cut_disables_the_columns`; `Locked_settings_disable_apply`;
  `Stem_chips_wait_for_stems`; `View_renders` (headless, blend and cut).
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~TransitionEditor"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): transition editor`.

### Task 17: The pencil, and the blend on the waveforms

**Files:**
- Modify: `src/Sholto.Interface.MainUI/PhraseTransitions/{ITransitionChipViewModel,TransitionChipViewModel,TransitionWindowFactory,ITransitionWindowFactory}.cs`,
  `Views/TransitionChip.axaml`
- Modify: `src/Sholto.Interface.MainUI/Controls/PhraseTransitions/{WaveformTransitionWindow,WaveformTransitionPainter}.cs`,
  `Controls/WaveformControl.cs` (only if the layer needs it)
- Modify: `src/Sholto.Interface.MainUI/ViewModels/DeckViewModel.cs` (subscribe `TransitionSettingsChanged` for the shape)
- Test: the chip, window factory and painter tests from tasks 7, 8 and 10 (add cases)

**Interfaces:**
- Consumes: `TransitionSettingsChanged` (task 12); `TransitionLanes`' rule (task 15) for the picture.
- Produces: `ITransitionChipViewModel.CanEdit` (Editable and Armed/PreRoll), `Edit` (an `ICommand`) and
  `event Action? EditRequested`, which `Edit` raises (task 19 connects it to the editor, so the chip factory's
  constructor does not change); `WaveformTransitionWindow` gains
  `TransitionShape Shape` and `int LengthBars`; `ITransitionWindowFactory.Create` takes the shape.

Picture: queued shows the shape icon (Blend or Cut) and the accent pencil beside the clock; Running draws, inside the
window, the outgoing level stepping down and the incoming stepping up, one step per bar, in the deck colours; Cut draws
a single line.

- [ ] **Step 1: Write the failing tests:** `Pencil_shows_while_editable`; `Pencil_hides_while_mixing`;
  `Edit_raises_EditRequested`; `Queued_shows_the_shape`; `Running_blend_draws_eight_steps`;
  `Cut_draws_one_line`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~PhraseTransitions|FullyQualifiedName~TransitionChip"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): pencil and blend picture`.

### Task 18: Blend and Cut at the decks

**Files:**
- Create in `src/Sholto.App/Transitions/`: `IDeckAutomation.cs`, `DeckAutomation.cs`, `IDeckAutomationFactory.cs`,
  `DeckAutomationFactory.cs`, `TransitionTouches.cs`, `ITransitionTouchWatcher.cs`, `TransitionTouchWatcher.cs`,
  `BlendCutAutomation.cs`
- Modify: `src/Sholto.App/Transitions/TransitionConductor.cs` (`store.Lock()` on the line, `store.Reset()` on Done and
  Cancelled; `LengthBars` from the automation into `TransitionChanged`)
- Modify: `src/Sholto.App/Performance/{IPerformanceFactory,PerformanceFactory,PerformanceStack}.cs` (build `BlendCutAutomation` instead of
  the gate; the stack exposes `ITransitionSettingsStore TransitionSettings`)
- Modify: `src/Sholto.Host/InputStackFactory.cs`, `tools/Sholto.Interface.Bench/Headless/HeadlessInputStackFactory.cs`
  (register `ChangeTransitionSettings` through `gatedRegistry`)
- Delete: `src/Sholto.App/Transitions/GateAutomation.cs` and `GateAutomationTests.cs`
- Modify: `tests/Sholto.App.Tests/Transitions/TransitionSim.cs`; Test: `tests/Sholto.App.Tests/Transitions/BlendCutAutomationTests.cs`

**Interfaces:**
- Consumes: `AutomationGain` (task 3), the caps (task 13), the store (task 14), the lanes (task 15), the conductor's
  `ITransitionAutomation` (task 9).
- Produces:
  ```csharp
  public interface IDeckAutomation
  {
      void SetGain(double gain);
      void SetEqCap(int band, double cap);
      void SetStemCap(int group, double cap);
      void ReleaseEq(int band);       // cap back to 1
      void ReleaseStem(int group);
      void ReleaseAll();              // gain 1, every cap 1
  }
  public interface IDeckAutomationFactory { IDeckAutomation Create(int deck); }
  public readonly record struct TransitionTouches(int Deck, bool[] Eq, bool[] Stems, bool Gain);   // Eq/Stems by index
  public interface ITransitionTouchWatcher
  {
      void Baseline(TransitionPlan plan);            // EQ knobs, stem flags and levels, each deck's EffectiveGain
      TransitionTouches Poll(int deck);              // what moved past TouchDeadZone since the baseline
  }
  ```
  `PerformanceFactory.Build` gains `ICrossfadeCurve crossfade` for the lanes (the Host passes the curve `CoreFactory`
  gets). `DeckAutomation` reaches the deck the way `MixerCommandHandlers.SetEq` (`DeckFor(deck).Effects`) and
  `PadCommandHandlers.SetStem` (`.Stems`) do.

`BlendCutAutomation` with `s = store.Current`:
- **Begin** (pre-roll): incoming gain 0; IN caps (stem off → 0, LOW/MID/HIGH levels); touch baseline.
- **Advance**: each frame, a touched EQ band or stem on either deck releases that lane at once, at any stage; while
  Running, a change in a deck's `EffectiveGain` (its channel fader or the crossfader: the DJ's own mix) releases that
  deck's gain lane, gliding to 1 over `ReleaseGlideBeats`. Gains from `lanes.Mix(s.Shape, LengthBars, barsIn)`. On the line, OUT caps start
  (Blend only). Returns true when `barsIn >= LengthBars` (Cut: on the line).
- **Finish**: release every cap on both decks (IN LOW returns here, the window's end line); incoming gain 1; pause
  the outgoing deck unless its gain lane was released by a touch; then its gain back to 1.
- **Abort**: `ReleaseAll` on both decks.
- `LengthBars`: `options.LengthBars` for Blend, 0 for Cut, read from the store when the transition is armed.

- [ ] **Step 1: Write the failing tests:** `Blend_steps_out_and_in_each_bar` (in bar 0, B mixer volume = DJ channel x
  curve B at 1/9, A = DJ channel x curve A at 1/9); `Faders_stay_the_ceiling` (B channel 0.5 → B never above 0.5);
  `In_low_is_off_until_the_end_line` (B low cap 0 from pre-roll, 1 after Finish); `Touching_in_low_releases_it` (B low
  knob moved 0.1 before the line → cap 1 that frame); `Raising_the_incoming_fader_before_the_line_keeps_the_blend`
  (Review Focus 4); `A_crossfader_move_while_running_releases_the_gains_it_moved`; `Outgoing_pauses_at_the_end`;
  `Outgoing_keeps_playing_when_the_dj_took_its_fader`; `Cut_swaps_on_the_line_and_pauses_the_outgoing_deck`;
  `Cut_ignores_the_columns`; `An_out_stem_off_caps_that_group_from_the_line`; `Abort_releases_every_cap`;
  `Settings_lock_on_the_line_and_reset_after_done`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~Transitions"`.
- [ ] **Step 3: Implement**; delete the gate and its tests; keep task 9's conductor tests green (update the ones that
  assumed `LengthBars == 0`).
- [ ] **Step 4: Run, expect PASS**, plus `dotnet build Sholto.slnx`.
- [ ] **Step 5: Finish** with `feat(transitions): blend and cut`.

### Task 19: The editor in the window

**Files:**
- Modify: `src/Sholto.Interface.MainUI/ViewModels/{MainViewModel,MainViewModelFactory}.cs` (`TransitionEditor` built
  by the editor factory; `TransitionChip.EditRequested` opens it)
- Modify: `src/Sholto.Interface.MainUI/Views/MainWindow.axaml` (a `modal:ModalShell` bound to `TransitionEditor` with
  `v:TransitionEditorOverlay`, next to the tour's)
- Modify: `src/Sholto.Host/LiveEntities.cs`, `tools/Sholto.Interface.MainUI.Harness/Ui/{BenchAppFactory,UiScenarioDriver}.cs`
  (click target `TransitionEdit` presses the chip's pencil), `tests/Sholto.Interface.MainUI.Tests/TestMainViewModelFactory.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/PhraseTransitions/MainViewModelTransitionEditorTests.cs`

**Interfaces:**
- Consumes: tasks 16 and 17.
- Produces: `MainViewModel.TransitionEditor`; harness click target `TransitionEdit` (used by task 24).

- [ ] **Step 1: Write the failing tests:** `Pencil_opens_the_editor` (chip `Edit` → `TransitionEditor` open);
  `Editor_closes_on_apply`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~MainViewModelTransitionEditorTests"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(transitions): editor in the window`.

### Task 20: Phase-2 proof and notes

**Files:**
- Modify: `tools/Sholto.Interface.MainUI.Harness/State/UiStateSnapshot.cs` (per deck: playing, and the transition
  settings' shape and editable flag)
- Create: `docs/plans/phrase-transitions/proof/phrase-transition-blend.json`, `…/phrase-transition-cut.json`
- Modify: `CHANGELOG.md`, `docs/features.md`

- [ ] **Step 1: Write the scenarios** as task 11's, the second clicking `TransitionEdit`, then the Cut tile, then Apply.
- [ ] **Step 2: Run both.** Expected: Blend → stage Done 8 bars after the line, deck 1 paused, deck 2 playing; Cut →
  Done on the line, deck 1 paused. Screenshot the editor and look at it.
- [ ] **Step 3: Rewrite the CHANGELOG line** to the docs plan's full wording (blend, bass held back, pencil, stems and
  EQ) and the features.md bullet to match.
- [ ] **Step 4: Finish** with `feat(transitions): phase-2 proof and notes`. Then desk check D2.

---
## Phase 3: every step on its sample (waves 8-9)

### Task 21: Scheduled gain steps on the audio thread

**Files:**
- Modify: `src/Sholto.App.Audio/{IMixSource,IDeckMixer,DeckMixer,Deck,CueOutputRouter,StemMixDataProvider}.cs`
- Modify: `src/Sholto.App/Decks/{IDeckGain,DeckGain,IDeckSession,DeckSession}.cs`
- Test: `tests/Sholto.App.Audio.Tests/{CueOutputRouterStepTests,DeckMixerStepTests}.cs`, `tests/Sholto.App.Tests/Decks/DeckGainTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  // IDeckGain, IDeckSession (app thread). atSec is track time; AutomationGain becomes gain once the step has played.
  void ScheduleAutomationGain(double atSec, double gain);
  // IDeckMixer (app thread): one pending step, published with Volatile, replacing any earlier one
  void ScheduleVolume(long atSourceFrame, float volume);
  // IMixSource (audio thread; default member returns false so other sources are untouched)
  bool TakeStep(int frames, out int offset, out float volume) { offset = 0; volume = 0; return false; }
  ```
  The source maps the step's track frame into this buffer from its position before and after the read (so tempo
  changes scale the offset). The router keeps `MasterGain` up to `offset`, ramps to `volume` over a 64-frame
  de-click ramp (`const`, a DSP fact), and holds `volume` after it; the mixer then makes `volume` its `Volume`.
  No allocation and no locks on the audio thread.

- [ ] **Step 1: Write the failing tests** (a synthetic `IMixSource` of constant 1.0 samples):
  `Step_lands_on_its_sample` (offset 1000 in a 2048 buffer, 0 → 1: samples before 1000 are 0, from 1064 are 1, the
  ramp rises monotonically); `No_step_keeps_the_scalar_gain`; `A_step_allocates_nothing` (the allocation helper the
  router tests use); `DeckMixerStepTests.Offset_scales_with_playback_rate` (rate 1.1); `A_later_step_waits`;
  `DeckGainTests.Scheduled_gain_becomes_the_automation_gain`.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Audio.Tests --filter "FullyQualifiedName~StepTests"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS**, plus `dotnet build Sholto.slnx`.
- [ ] **Step 5: Finish** with `feat(transitions): sample-accurate gain steps`.

### Task 22: `analyse` in the headless Bench

**Files:**
- Create: `tools/Sholto.Interface.Bench/Headless/{IHeadlessAnalysisFactory,HeadlessAnalysisFactory}.cs`
- Modify: `tools/Sholto.Interface.Bench/Headless/HeadlessScenarioDriver.cs`, `tools/Sholto.Interface.Bench/Scenario/ScenarioRunner.cs`
  (`analyse` runs headless instead of needing the ui host), the headless host factory that builds the driver
- Test: `tests/Sholto.Interface.Bench.Tests/HeadlessAnalyseTests.cs`

**Interfaces:**
- Produces: the `analyse` step in `headless` scenarios, with the fields the harness's step takes; the deck gets a
  made-up constant grid the way `ShowcaseAnalysisFactory` (MainUI harness) makes one, so sections and the phrase grid
  are published.

- [ ] **Step 1: Write the failing test:** `Analyse_gives_the_deck_a_grid` (load `synth-124bpm.wav`, analyse at 124 BPM;
  the deck's state shows 124 BPM and a non-empty section list).
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.Interface.Bench.Tests --filter "FullyQualifiedName~HeadlessAnalyseTests"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Finish** with `feat(bench): analyse in headless scenarios`.

### Task 23: Automation schedules its steps, and the onset proof

**Files:**
- Modify: `src/Sholto.App/Transitions/{ITransitionAutomation,BlendCutAutomation,IDeckAutomation,DeckAutomation,TransitionConductor,TransitionOptions}.cs`
- Modify: `tests/Sholto.App.Tests/Transitions/{BlendCutAutomationTests,TransitionOptionsDefaultsTests}.cs`
- Create: `docs/plans/phrase-transitions/proof/onset.json` (headless scenario)
- Test: `tests/Sholto.Interface.Bench.Tests/TransitionOnsetTests.cs`

**Interfaces:**
- Consumes: tasks 21 and 22.
- Produces: `IDeckAutomation.ScheduleGain(double atSec, double gain)`; `TransitionOptions.ScheduleLeadSec = 0.05`;
  the conductor also calls `Advance` during pre-roll with `barsIn < 0` so the line's step can be scheduled ahead.

Each gain step (the line, every blend bar, the end) is scheduled once, when its bar starts within `ScheduleLeadSec`,
at `Seconds(deck, bar)`; touches and releases stay immediate.

- [ ] **Step 1: Write the failing tests:** `Steps_are_scheduled_at_their_bars` (the spy records
  `ScheduleGain(Seconds(B, ToBar), curve at 1/9)` before the line); `A_step_is_scheduled_once`; the defaults test
  pins `ScheduleLeadSec`; `TransitionOnsetTests.Incoming_sound_starts_on_the_line`: run the scenario (both decks the
  synth fixture, analysed; deck 1's channel fader at 0 so only deck 2 sounds; play deck 1; queue deck 2; render) and
  assert the first non-silent sample is within 48 samples (1 ms) of the line's time.
- [ ] **Step 2: Run, expect FAIL:** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~Transitions"` and
  `dotnet test tests/Sholto.Interface.Bench.Tests --filter "FullyQualifiedName~TransitionOnsetTests"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.** Put the measured onset error in the commit body.
- [ ] **Step 5: Finish** with `feat(transitions): transitions land on the sample`. CHANGELOG: nothing if the
  phrase-transitions line is still under `## Unreleased`; otherwise `### Improved` "Phrase transitions now land on
  the exact beat." Then desk check D3.

---

## Docs (waves 10-11, the final waves)

The copy rules, promise and positioning gates are in the docs plan, copied here where a task needs them. Copy what
shipped: T is Deck 1 and Shift + T Deck 2; there is no Esc cancel; there is no TRANSITION pad page; if a release
carries phase 1 only, drop "blends", "pencil", "stems" from every line. Never name another DJ product.

### Task 24: Capture scenarios and pictures

**Files:**
- Modify: `tools/Sholto.Interface.MainUI.Harness/DocScreenshots/{scenarios,compose}.py`,
  `tools/Sholto.Interface.MainUI.Harness/SiteCaptures/{scenarios,encode}.py`
- Create: `pictures/phrase-transition.webp` (animated), `pictures/transition-editor.webp` (2× still)

- [ ] **Step 1: Doc scenario `transition`:** the hero base with deck 2 loaded and paused, deck 1 a few bars before a
  phrase line; `key T` shifted (queue deck 2); frames at 1×: queued (8 bars), last bar (1 bar, beat cells), mid-blend
  (deck 1 stepping down, deck 2 up), done. `wait` between frames.
- [ ] **Step 2: compose.py:** crop to both decks and the sync strip; animated WebP like `theme-tryon` (about 1100 ms a
  frame, last held about 2 s); a 2× still of the editor through click target `TransitionEdit`, cropped to the panel.
- [ ] **Step 3: Site scenario and `encode.py`:** the same story on the two tracks `decks` already uses;
  `anim("transition", …, mp4=True, webp_w=720)` with a reduced-motion still at the 1-bar frame. **Do not run it in the
  cloud**: it reads the maintainer's library (desk check D4). The same clip is the footage for the transition shot in the
  promo video, which is made outside this repo.
- [ ] **Step 4: Run `capture.sh` for the two doc pictures and look at every frame.**
- [ ] **Step 5: Finish** with `docs(transitions): capture scenarios and pictures`.

### Task 25: README, guide pages and changelog

**Files:** `README.md`, `docs/deck.md`, `docs/features.md`, `docs/README.md`, `CHANGELOG.md`

- [ ] **Step 1: README:** a `## Phrase transitions` picture section first, right after Install, with
  `pictures/phrase-transition.webp` (alt text names the four frames), the promise "**Press SHIFT + PLAY. The next track
  comes in on the next phrase.**", one sentence on the countdown and the pencil, and
  `[How it works](docs/deck.md#phrase-transitions)`. Add "phrase transitions" first in "And the rest".
- [ ] **Step 2: docs/deck.md:** `## Phrase transitions` as the first section (and in the intro): the picture, then
  bold-lead blocks **Queue it**, **Countdown**, **What happens**, **Change it** (editor picture), **Your hands win**,
  **Needs** (both decks analysed; stems ready for the stem chips; the tempo within reach, as Magnalock). Link
  `#section-map` and `#magnalock`; add a "see Phrase transitions" line to Section map.
- [ ] **Step 3: docs/features.md and docs/README.md:** the Playing and mixing bullet (rewrite task 20's), the
  "**SHIFT + PLAY queues the deck.**" paragraph in Your DDJ-FLX4, the Keyboard entries, the editor still with a
  caption; in the guide, the Keyboard at a glance row "**T** / **Shift + T** | Queue Deck 1 / Deck 2 to come in on the
  other deck's next phrase; again to cancel" and a What's on screen item for the chip and pencil. Check the faceplate
  guide entry from task 5 is there.
- [ ] **Step 4: CHANGELOG:** one `### New` line under `## Unreleased` in the docs plan's wording (replacing task 20's).
- [ ] **Step 5: Finish** with `docs(transitions): phrase transitions in the guide`.

### Task 26: The website

**Gate:** D4's `site/assets/transition.mp4`, `transition.webp`, `transition-still.webp` and
`transition-editor.webp` are on `develop`.

**Files:** `site/index.html`

- [ ] **Step 1: Feature article** `<article class="feat" id="transitions">` first, before `#stems`, flipping the
  `flip` classes after it so the zig-zag still alternates. Eyebrow: the SHIFT and PLAY keycaps then "Transitions";
  h3 "The next track comes in on the next phrase."; two short paragraphs (the whole transition, not just the start;
  one button on the controller; an early press still lands on the line); a muted "Needs both tracks analysed."
- [ ] **Step 2: Media:** a lazy, muted, looping `<video data-lazyplay … preload="none">` with `transition.mp4`, poster
  `transition-still.webp`, an `<img>` fallback, caption "8 bars, 1 bar, mixing."; a second figure with the editor.
- [ ] **Step 3: Nav and hero:** `#transitions` first in the header links; a "⇧ PLAY Queue" chip in the hero foot.
- [ ] **Step 4: Run `python3 site/check.py`**: links, anchors, first view ≤ 600 KB.
- [ ] **Step 5: Finish** with `docs(site): phrase transitions`. The site goes live with the release (pages.yml).

---

## Desk checks (the maintainer's decks)

| # | Gate for | What the maintainer does | Pass |
|---|---|---|---|
| D0 | D1 | Holds SHIFT, presses PLAY on each deck; the desktop logs the MIDI | Note 0x47 on 0x90 / 0x91 (result below) |
| D1 | Wave 4 | Queues three real pairs; presses early; cancels | In on the line, right bar |
| D2 | Wave 8 | Blend and Cut by ear; touches IN LOW; raises the fader early | Smooth, no clicks, hand wins |
| D3 | Wave 10 | Cuts and first downbeats by ear; records a mix | Tight |
| D4 | Task 26 | Runs the SiteCaptures transition scenario on the desktop | Site assets on `develop` |
| D5 | Release | The normal RC test | As usual |

If D0 finds a different note, a builder changes `ShiftPlayNote` before D1. Everything else runs in the cloud.

**D0 result (2026-12-20): pass after fix.** aseqdump on the maintainer's DDJ-FLX4: holding SHIFT sends note 0x3F (63) on
channels 0/1; SHIFT + PLAY sends Note On 0x0E (14), velocity 127, on channel 0 (0x90) for deck 1 and channel 1 (0x91)
for deck 2. It never sends 0x47, the planned value (which is also the deck-2 LOAD note, on channel 7).
`DdjFlx4Options.ShiftPlayNote` changed from 0x47 to 0x0E; `DdjFlx4MappingShiftPlayTests` pins the new note and that
the LOAD note never queues.

## Done when

- [ ] Tasks 1-26 merged into `develop`, each with a full-suite count in its commit body and no failures.
- [ ] The phase-1 and phase-2 proof scenarios in `docs/plans/phrase-transitions/proof/` give the expected state.
- [ ] `TransitionOnsetTests`: onset within 1 ms of the line.
- [ ] D0-D4 passed; D5 at release.
- [ ] `python3 site/check.py` passes; every new picture looked at.
