# Saved loops, memory cues and manual loop in/out: implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give Sholto the everyday loop and cue tools every rival has: manual LOOP IN / LOOP OUT, saved loops per track (store, list, recall, one active loop), unlimited coloured and named memory cues on the waveform and overview, and CUE/LOOP CALL to step through them, on the DDJ-FLX4, the keyboard and the screen.

**Architecture:** One new App area per job: `Decks/Loops` (manual loop in/out, reloop, edge adjust) drives the existing `IDeckLooping` engine through two new calls; `Decks/MemoryCues` (memory cues and saved loops) keeps each deck's list, persists it through a new store on the existing `Markers` table, and arms the active loop on the frame clock; `Decks/MarkerGrid` moves every saved position (memory cues, saved loops, hot cues, the cue point) when the DJ adjusts the beatgrid. Interfaces send Commands and draw from two new state events.

**Tech Stack:** .NET 10, AvaloniaUI 11, EF Core + SQLite, xUnit.

**Spec:** gap #4 of `~/.claude/plans/sholto-feature-gaps.md`, the decisions in [README.md](README.md) (the "Decisions" table is the spec), and the two pictures beside it.

## Global Constraints

- Follow `CLAUDE.md`: no statics (except extension methods and what is forced), primary constructors, one type per file, Factories for construction, options for tunables (with a defaults test, registered in `SholtoOptions`), no colour literals (theme JSON only), `Interface.*` → `Data` only.
- New files go in the feature folder named in each task, namespace = project root + folder path.
- Every new `_ = XAsync()` target has a top-level try/catch (`tests/Sholto.Architecture.Tests/NoUnobservedFireAndForgetTests.cs` only shrinks).
- Quantize = the area's `SnapToBeat` option (default **true**), snapping to the **nearest beat** of the deck's effective grid (`IDeckSession.SectionGrid`). An empty grid never snaps.
- Positions are track seconds everywhere (Data, App, Storage). Bars/beats are display only.
- Loops still need stems loaded (`DeckLooping` refuses without a `StemMixDataProvider`); this plan does not change that.
- **Code waves do not touch** `CHANGELOG.md`, `README.md`, `docs/` or `pictures/`: wave 5 writes them all (an exception to CLAUDE.md's "same commit" rule, asked for by the maintainer).
- **Tests:** per-task TDD on the new test being written is fine; do not run the full suite between steps. Each builder runs `dotnet test Sholto.slnx` **once**, after merging the latest `develop`, before the final push, and puts the pass/fail counts in the commit body.
- **Landing:** each builder works in its own worktree off `origin/develop`, branch `feat/saved-loops-<task id>` (cloud: its `claude/*` branch), merges the latest `develop` in, pushes, opens a PR into `develop` and merges it itself (`gh pr create -R freedomfirst26/sholto --base develop` then `gh pr merge --merge --delete-branch`). No Co-Authored-By trailer. Agents may commit and push without asking.
- Shared files (see [Shared files](#shared-files-with-the-parallel-plans)): append-only edits, merge `develop` before starting and again before pushing.

## Review Focus

1. **OUT snapped behind the playhead.** Playing at 10.02 s, OUT snaps to 10.00 s: the loop must still wrap (the deck jumps back one loop length), not play on past an "engaged" loop. Test in B4.
2. **Track changed while the store answers.** Load track X, press MEMORY, load track Y before the write returns: Y's list never shows X's point, and X's point is saved on X. Test in C1.
3. **MEMORY pressed twice on the same spot / DELETE with nothing called.** No duplicate row; DELETE does nothing. Tests in C1.
4. **No stems yet (or no stem worker).** IN then OUT does nothing audible, leaves no pending IN and no lit loop LEDs, and does not throw. Test in B4.
5. **Grid adjusted vs grid reloaded.** Only a DJ adjustment (nudge, fine nudge, BPM edit, two-point, reset) moves saved positions; loading a track or re-analysing it never does. Tests in A2 and D1.

---

## Decisions (what the builders build)

Full table with reasons in [README.md](README.md#decisions). The behaviour each task must reproduce:

**Manual loop (B4).** IN with no loop running sets a pending loop-in at the playhead (snapped), IN LED blinks; IN again moves it. OUT with a pending IN engages the loop from IN to the playhead (snapped; if that is at or before IN, IN + 1 beat). If the playhead is already at or past the new OUT, the deck jumps back by the loop length so it wraps at once. OUT with no pending IN and no loop does nothing. With a loop running: IN moves the loop-in to the playhead, OUT moves the loop-out to the playhead (same jump-back rule); neither may make the loop shorter than `MinLengthSec` (refused). Shift+IN / Shift+OUT toggle IN ADJUST / OUT ADJUST (only with a loop running): the jog then moves that edge by `AdjustSecsPerTick` per tick (never snapped), touch does not scratch, the edge's LED blinks; the mode ends on the same chord again, the other edge's chord (switches), or the loop ending. RELOOP (Shift + 4 BEAT/EXIT, keyboard L): with no loop, re-engage the deck's last loop of this track and jump to its start; with a loop running, jump to its start. 4 BEAT/EXIT keeps today's job.

**Memory cues and saved loops (C1).** A memory point is a memory cue (one position) or a saved loop (start + end). Unlimited per track, coloured (the 8 `CueColour`s; default Red for cues, Orange for loops), optional name. MEMORY (Shift + CUE/LOOP ▶, keyboard M): a loop running → save it as a saved loop (unless an identical one, ±1 ms both ends, exists); else save a memory cue at the playhead (snapped; not when one lies within `CallToleranceSec`). CUE/LOOP CALL ◀ / ▶: a loop running → halve / double it (today's job); else jump to the previous / next memory point (previous = last start < playhead − `CallToleranceSec`; next = first start > playhead + `CallToleranceSec`; no wrap). Calling a memory cue seeks there (a playing deck keeps playing, a paused one stays paused, so CUE then sets the cue point there, as today). Calling a saved loop seeks to its start and engages it. DELETE (Shift + CUE/LOOP ◀, keyboard Backspace) deletes, in order of preference: the saved loop that is running (bounds ±1 ms), else the last point CALL jumped to, else a point within `CallToleranceSec` of the playhead; else nothing. **Active loop:** at most one saved loop per track is active; when the playhead crosses its start going forward (previous frame < start ≤ now < end) with no loop running, it engages. Old `M` markers (kind `Memory`, no colour) load as Red memory cues; old `In`/`Out` markers and `MarkerLink` are left alone.

**Grid follow (D1).** When the DJ adjusts the grid, every saved position on that track (memory cues, saved loop ends, hot cues, the cue point) moves with the beat line it sits nearest: `Map(sec, before, after)` below. A fine nudge (10 ms) moves them 10 ms; a whole-beat nudge (a downbeat relabel) leaves them on the same audio; a BPM edit moves each one with its beat. The running loop keeps today's rule (it shifts by the nudge delta, `DeckLooping.ShiftLoop`).

**Screen (B5, C2).** See [deck-memory.svg](deck-memory.svg). Waveform: memory cue = line + flag in its colour, name beside the flag when set; saved loop = bracket bar along the top (outline when inactive, filled + star when active); hot cue = line + numbered tab in its colour; pending loop-in = dashed line with an arrow tab; the running loop gets drag handles on both edges. Minimap: memory cues as coloured triangles on the top edge, saved loops as coloured bars on the bottom edge (dim when inactive), hot cues as small coloured triangles on the bottom edge. A memory chip under the waveform (pin icon + count, loop icon + count) opens a memory panel that slides over the disc like the tune editor: one row per point (colour dot, kind icon, bar.beat, name, loop length in beats, active star for loops, delete ×). Click a row or a flag = call. Double-click the name = rename. Click the dot = 8 swatches. Drag a flag or a saved-loop bracket end = move (snapped unless Alt held). Drag a running-loop handle = resize. Right-click a flag = context menu (Rename, Colour, Active, Delete).

**Controls.** See [flx4-loop-section.svg](flx4-loop-section.svg).

| Control | Plain | With SHIFT |
|---|---|---|
| IN (0x10) | Loop in | IN ADJUST (0x4C) |
| OUT (0x11) | Loop out | OUT ADJUST (0x4E) |
| 4 BEAT/EXIT (0x4D) | 4-bar loop / exit (today) | RELOOP (0x50) |
| CUE/LOOP CALL ◀ (0x51) | Loop ½× / previous point | DELETE (0x3E) |
| CUE/LOOP CALL ▶ (0x53) | Loop 2× / next point | MEMORY (0x3D) |
| Jog (in ADJUST) | Moves the loop edge | same |

Keyboard (Shift = deck 2, as today): **I** loop in, **O** loop out, **L** reloop, **[** / **]** CUE/LOOP CALL ◀ / ▶, **M** MEMORY (was "drop a marker"), **Backspace** DELETE. Free of the phrase-transitions plan's **T** and of the key-lock plan.

## Data model

`Sholto.Data` (A1):

```csharp
public readonly record struct MemoryPoint(int Id, double StartSec, double? EndSec, CueColour Colour, string? Name, bool IsActiveLoop)
{ public bool IsLoop => EndSec is not null; }
public enum CallDirection { Previous, Next }
public enum LoopEdge { None, In, Out }
// Commands (all ICommand, Origin last)
PressLoopIn(int Deck, Origin Origin); PressLoopOut(int Deck, Origin Origin); Reloop(int Deck, Origin Origin);
ToggleLoopAdjust(int Deck, LoopEdge Edge, Origin Origin); MoveLoopEdge(int Deck, LoopEdge Edge, double Sec, Origin Origin);
PressCueLoopCall(int Deck, CallDirection Direction, Origin Origin); DeleteCalledMemory(int Deck, Origin Origin);
CallMemoryPoint(int Deck, int Id, Origin Origin); UpdateMemoryPoint(int Deck, MemoryPoint Point, Origin Origin);
DeleteMemoryPoint(int Deck, int Id, Origin Origin);
// State events (IStateEvent, Slot => Deck)
DeckMemoryChanged(int Deck, MemoryPoint[] Points);          // sorted by StartSec; shared by reference
DeckLoopEditChanged(int Deck, double? PendingInSec, LoopEdge Adjusting);
```

`AddMarker` stays as the MEMORY command (its doc changes); `MarkerAdded` gains `bool IsLoop = false` (the tour and the toast keep working).

Storage (B1): the existing `Markers` table. `MarkerKind` gains `Loop` (stored as text, no migration for it); `Marker` gains `EndSecs double?` and `IsActiveLoop bool` (migration `AddSavedLoops`). `Colour` and `Label` now apply to every kind (`Label` is the name). Positions stay in seconds: the App rewrites them when the DJ adjusts the grid (D1), which is simpler than storing beats and is the only moment a correction should move them. (The phrase-transitions investigation's "bars + grid version" fits phrase plans, which must follow downbeat relabels; cues must not.)

---

## Waves and ownership

| Wave | Task | Owns (writes) | Needs |
|---|---|---|---|
| 1 | A1 Bus contracts | `src/Sholto.Data` new files, `AddMarker.cs`, `MarkerAdded.cs`; `tests/Sholto.Data.Tests` | — |
| 1 | A2 Loop engine + grid event | `src/Sholto.App.Audio/{IDeckLooping,DeckLooping,IDeckBeatgrid,DeckBeatgrid}.cs`; their fakes in `tests/` `tools/`; `tests/Sholto.App.Audio.Tests` | — |
| 1 | A3 Cue colour theme | `src/Sholto.Interface.MainUI/Theming/*`, `Themes/defaults.json` | — |
| 2 | B1 Storage | `src/Sholto.App.Storage/**`, `src/Sholto.App.Library/Markers/` new files, `new DatabaseStack(` call sites, `tests/Sholto.App.Storage.Tests` | A1 |
| 2 | B2 FLX4 + guide + LEDs | `src/Sholto.Interface.Controller/**`, `src/Sholto.Interface.Controller.Mappings/**`, `src/Sholto.Interface.Faceplate.Devices/**`, `tests/Sholto.Interface.Controller.Tests`, `tests/Sholto.Interface.Faceplate.Tests` | A1 |
| 2 | B3 Keyboard | `src/Sholto.Interface.Keyboard/**`, `tests/Sholto.Interface.Keyboard.Tests` | A1 |
| 2 | B4 Manual loop | `src/Sholto.App/Decks/Loops/**`, `Decks/BeatSnap.cs`, `Decks/IBeatSnap.cs`, `Performance/{Platter,PerformanceFactory}.cs`, `CoreFactory.cs`, `CoreStack.cs`, `CommandHandlersFactory.cs`, `src/Sholto.Host/SholtoOptions.cs`; `tests/Sholto.App.Tests/Decks/Loops`, `tests/Sholto.Host.Tests` | A1 A2 |
| 2 | B5 Draw memory + hot cues | `src/Sholto.Interface.MainUI/Controls/{WaveformControl,WaveformBlitOperation,MinimapControl}.cs`, new `Controls/WaveformMemoryPainter.cs`, `ViewModels/{DeckViewModel,MainViewModel}.cs`, `Views/DeckView.axaml`; `tests/Sholto.Interface.MainUI.Tests` | A1 A3 |
| 3 | C1 Memory cues + saved loops | `src/Sholto.App/Decks/MemoryCues/**`, delete `Decks/{DeckMarkers,IDeckMarkers}.cs`, `LoopCommandHandlers.cs`, `Lifecycle/AppLifecycle.cs`, `CoreFactory.cs`, `CoreStack.cs`, `CommandHandlersFactory.cs`, `SholtoOptions.cs`; `IMarkerService` removal (`MarkerService.cs`, `DatabaseStack*.cs`, call sites); `tests/Sholto.App.Tests`, `NoUnobservedFireAndForgetTests.cs` | B1 B4 |
| 3 | C2 Memory panel + mouse editing | `src/Sholto.Interface.MainUI/Views/MemoryPanel.axaml(.cs)`, `ViewModels/MemoryPanelViewModel.cs`, `ViewModels/MemoryRowViewModel.cs`, `Themes/MemoryIcons.axaml`, `Views/DeckView.axaml(.cs)`, `ViewModels/DeckViewModel.cs`, `Controls/{WaveformControl,MinimapControl}.cs`, new `Controls/MemoryHitTester.cs`; MainUI tests | B5 |
| 4 | D1 Grid follow | `src/Sholto.App/Decks/MarkerGrid/**`, `Decks/{DeckHotCues,IDeckHotCues,DeckCuePoint,IDeckCuePoint}.cs`, their fakes, `CoreFactory.cs`, `CoreStack.cs`, `Lifecycle/AppLifecycle.cs`; tests | C1 |
| 5 | E1 Docs, changelog, pictures | `CHANGELOG.md`, `README.md` (only if headline), `docs/**`, `pictures/`, `tools/Sholto.Interface.MainUI.Harness/DocScreenshots/`, `src/Sholto.Interface.MainUI/Tutorial/tutorial.json` | all |

Tasks in one wave touch disjoint files and run at once. A wave starts when the previous wave is merged into `develop`.

---

## Wave 1

### Task A1: Bus contracts

**Files:**
- Create in `src/Sholto.Data/`: `MemoryPoint.cs`, `CallDirection.cs`, `LoopEdge.cs`, `PressLoopIn.cs`, `PressLoopOut.cs`, `Reloop.cs`, `ToggleLoopAdjust.cs`, `MoveLoopEdge.cs`, `PressCueLoopCall.cs`, `DeleteCalledMemory.cs`, `CallMemoryPoint.cs`, `UpdateMemoryPoint.cs`, `DeleteMemoryPoint.cs`, `DeckMemoryChanged.cs`, `DeckLoopEditChanged.cs`
- Modify: `src/Sholto.Data/AddMarker.cs` (doc: "MEMORY: save the running loop as a saved loop, else a memory cue at the playhead"), `src/Sholto.Data/MarkerAdded.cs` (add `bool IsLoop = false`)
- Test: `tests/Sholto.Data.Tests/MemoryPointTests.cs`

**Interfaces:** Produces exactly the types in [Data model](#data-model). Doc comments say what each does in a DJ's words (copy the Decisions section).

- [ ] **Step 1: Write the failing test** `MemoryPointTests.IsLoopIsTrueOnlyWithAnEnd`: `new MemoryPoint(1, 2.0, null, CueColour.Red, null, false).IsLoop == false`; with `EndSec: 4.0` → `true`.
- [ ] **Step 2:** Run `dotnet test tests/Sholto.Data.Tests --filter MemoryPointTests`; expect a compile failure.
- [ ] **Step 3:** Add the files (one type per file, `readonly record struct`s, state events implement `IStateEvent` with `public int Slot => Deck;` as `DeckLoopChanged` does).
- [ ] **Step 4:** Run the filter again; expect PASS.
- [ ] **Step 5:** Full suite once, merge, push, PR, merge (Global Constraints).

### Task A2: Loop engine calls and the grid-adjusted event

**Files:**
- Modify: `src/Sholto.App.Audio/IDeckLooping.cs`, `DeckLooping.cs`, `IDeckBeatgrid.cs`, `DeckBeatgrid.cs`
- Modify: every implementer in `tests/` and `tools/` (find with `rg -l ": IDeckLooping|IDeckBeatgrid" tests tools`: today `RecordingLooping`, `LoopingPorts`, `ScriptedPorts`, `AnalysisSwappingPorts`, `SeekRecordingPorts`, `F9BeatgridPorts`, …). `RecordingLooping` must record `EngageLoop`/`ResizeLoop` calls with their arguments and expose a settable `ActiveLoop` so App tests can script it.
- Test: `tests/Sholto.App.Audio.Tests/ManualLoopEngageTests.cs`, `tests/Sholto.App.Audio.Tests/GridAdjustedEventTests.cs`

**Interfaces:**
- Produces on `IDeckLooping`:
  - `void EngageLoop(double startSec, double endSec, double? lengthBeats)`: replaces any running loop (never toggles it off); end clamped to the track end; refused (Warn log, no change) without stems, with `end − start` under the existing 64-sample floor, or `start < 0`. Builds the wrap tail before publishing the region, as `EnableBeatLoop` does; fires `LoopChanged`; `ActiveLoopBeats = lengthBeats`.
  - `void ResizeLoop(double startSec, double endSec, double? lengthBeats)`: moves both edges of the running loop; no-op with no loop; same refusals; keeps a suspended wrap suspended.
  - Default-interface members `double? ActiveLoopStartSec` / `double? ActiveLoopEndSec` (the running loop in track seconds, the same conversion `DeckEventPublisher.PublishLoop` uses).
- Produces on `IDeckBeatgrid`: `event Action<Beatgrid, Beatgrid>? GridAdjusted` (before, after effective grids). Raised on the calling thread after `RegenerateGrid` by `NudgeGrid`, `NudgeGridFine`, `AdjustBpm`, `SetGridFromTwoPoints`, `ResetGrid`, only when the effective grid changed. Never raised by loading, analysis or `ResetForNewTrack`.

- [ ] **Step 1: Write the failing tests**
  - `EngageLoop_WithStems_SetsRegionAndBeats`: engage (10.0, 12.0, 4) → `ActiveLoopStartSec == 10.0` (±1e-4), `ActiveLoopEndSec == 12.0`, `ActiveLoopBeats == 4`, one `LoopChanged`.
  - `EngageLoop_WhileLooping_ReplacesNotExits`: engage twice → second region active.
  - `EngageLoop_WithoutStems_DoesNothing`: provider null → `ActiveLoop == null`, no event.
  - `ResizeLoop_WithoutLoop_DoesNothing`; `ResizeLoop_MovesBothEdges`.
  - `GridAdjusted_RaisedByNudgeWithBeforeAndAfter`: after `NudgeGridFine(0.01)` the event's `after.AnchorSec − before.AnchorSec == 0.01`.
  - `GridAdjusted_NotRaisedByLoad`: loading a track with a saved adjustment raises nothing.
- [ ] **Step 2:** Run `dotnet test tests/Sholto.App.Audio.Tests --filter "ManualLoopEngageTests|GridAdjustedEventTests"`; expect FAIL.
- [ ] **Step 3:** Implement; seconds → interleaved samples with the existing `SecondsToInterleavedSample`.
- [ ] **Step 4:** Run the filter; expect PASS. Then make every fake compile.
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

### Task A3: Cue colours in the theme

**Files:**
- Modify: `src/Sholto.Interface.MainUI/Themes/defaults.json` (new key `"cues"`), `Theming/SholtoThemeLoader.cs` (parse + schema doc comment), `Theming/SholtoTheme.cs` (or wherever the parsed theme record lives), `Theming/WaveformPalette.cs`, `Theming/WaveformPaletteFactory.cs`, `Theming/ThemeBrushesFactory.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/Theming/CueColoursTests.cs`

**Interfaces:** Produces `WaveformPalette.Cues` (`IReadOnlyList<Color>`, 8 entries, index = `(int)CueColour`) and brushes `SholtoCuePink`, `SholtoCueRed`, `SholtoCueOrange`, `SholtoCueYellow`, `SholtoCueGreen`, `SholtoCueAqua`, `SholtoCueBlue`, `SholtoCuePurple`.

Defaults (`defaults.json`, `"cues"`): pink `#FF4FA3`, red `#E62828`, orange `#FF8C2A`, yellow `#FFD63D`, green `#34F06F`, aqua `#2BD9C9`, blue `#3D8BFF`, purple `#9A6BFF`. A theme may override any of them; none of the bundled themes needs to.

- [ ] **Step 1: Write the failing tests** `DefaultsGiveEightCueColours` (a theme with no `cues` key yields the eight defaults above, in enum order) and `ThemeOverridesOneCueColour` (`"cues": {"red": "#112233"}` changes only Red).
- [ ] **Step 2:** Run the filter; expect FAIL.
- [ ] **Step 3:** Implement following the `stems` key's pattern.
- [ ] **Step 4:** Run; expect PASS.
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

---

## Wave 2

### Task B1: Storage for memory cues and saved loops

**Files:**
- Modify: `src/Sholto.App.Storage/Entities/{Marker,MarkerKind}.cs`, `MarkerService.cs`, `DatabaseStack.cs`, `DatabaseStackFactory.cs`
- Create: migration `AddSavedLoops` (`dotnet ef migrations add AddSavedLoops --project src/Sholto.App.Storage`; install `dotnet-ef` 10.x globally if missing), its Designer file and the updated `SholtoDbContextModelSnapshot.cs`
- Create: `src/Sholto.App.Library/Markers/IMemoryPointStore.cs`, `IMarkerGridStore.cs`
- Modify: every `new DatabaseStack(` call site in `src/`, `tests/`, `tools/`
- Test: `tests/Sholto.App.Storage.Tests/MemoryPointStoreTests.cs`, `MarkerGridRemapTests.cs`

**Interfaces:**
- Consumes: `MemoryPoint`, `CueColour` (A1).
- Produces:

```csharp
public interface IMemoryPointStore
{
    Task<IReadOnlyList<MemoryPoint>> ListAsync(Guid trackId);   // kinds Memory + Loop, by StartSec
    Task<MemoryPoint> AddAsync(Guid trackId, double startSec, double? endSec, CueColour colour); // Loop kind when endSec given
    Task UpdateAsync(Guid trackId, MemoryPoint point);          // start, end, colour, name, active; no-op if the id is not this track's
    Task DeleteAsync(Guid trackId, int id);
}
public interface IMarkerGridStore
{
    Task RemapAsync(Guid trackId, Func<double, double> map);    // every marker of the track, all kinds: PositionSecs and EndSecs, one SaveChanges
}
```

`MarkerService` implements both (and keeps `IMarkerService` until C1 removes its last user). `DatabaseStack` gains `IMemoryPointStore MemoryPoints` and `IMarkerGridStore MarkerGrid`; the factory passes the same `MarkerService`. A row with no colour reads as Red (Memory) or Orange (Loop). `UpdateAsync` with `IsActiveLoop = true` clears `IsActiveLoop` on the track's other rows in the same save. `LabelledTrackReader` keeps reading only kind `Memory` (the phrasing bench's labels) — do not change it.

- [ ] **Step 1: Write the failing tests** (SQLite in-memory, as `HotCueServiceTests` does):
  - `ListReturnsCuesAndLoopsSortedNotHotCues`: rows Memory 30 s, Loop 10–12 s, Hot 5 s → two points, 10 s first, the loop's `EndSec == 12`.
  - `LegacyMemoryRowReadsAsRed`: a Memory row with `Colour = null` → `CueColour.Red`.
  - `AddLoopThenUpdateNameColourActive` round-trips every field.
  - `ActivatingOneLoopDeactivatesTheOther`.
  - `UpdateOfAnotherTracksIdDoesNothing`.
  - `RemapMovesEveryKindAndBothEnds`: map `s => s + 1` over Memory 1, Loop 2–3, Hot 4, Cue 5 → 2, 3–4, 5, 6.
- [ ] **Step 2:** Run `dotnet test tests/Sholto.App.Storage.Tests --filter "MemoryPointStoreTests|MarkerGridRemapTests"`; expect FAIL.
- [ ] **Step 3:** Entity + migration + service + stack.
- [ ] **Step 4:** Run the filter; expect PASS.
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

### Task B2: FLX4 loop section, guide and loop LEDs

**Files:**
- Modify: `src/Sholto.Interface.Controller.Mappings/DdjFlx4/{DdjFlx4Options,DdjFlx4Mapping}.cs`
- Modify: `src/Sholto.Interface.Controller/ControllerEvent.cs`, `Gestures/{GestureIds,GestureRecognizer,GestureCommandTranslator}.cs`, `ControllerFeedback.cs` (and `IControlSurface`/`Controller.cs` if the LED calls need a blink state)
- Modify: `src/Sholto.Interface.Faceplate.Devices/DdjFlx4/ddj-flx4.guide.json` (and the DDJ-FLX4 faceplate drawing if IN and OUT have no shapes)
- Test: `tests/Sholto.Interface.Controller.Tests/` (mapping, recognizer, `GestureCommandTranslatorTests` table, `GestureIdsTests`, `ControllerFeedbackTests`), Faceplate coverage tests

**Interfaces:**
- Consumes: A1 commands and enums.
- Options (all on `Deck0Channel`/`Deck1Channel`; comment: "Mixxx's DDJ-FLX4 values, not yet captured on this unit"): `LoopInNote = 0x10`, `LoopOutNote = 0x11`, `LoopInAdjustNote = 0x4C`, `LoopOutAdjustNote = 0x4E`, `ReloopNote = 0x50`, `MemoryDeleteNote = 0x3E`, `MemorySaveNote = 0x3D`. `BeatLoopHalveNote`/`BeatLoopDoubleNote` keep their values; their docs say they are CUE/LOOP CALL ◀ / ▶.
- `ControllerEvent` adds `LoopIn(int Deck)`, `LoopOut(int Deck)`, `LoopAdjust(int Deck, LoopEdge Edge)`, `Reloop(int Deck)`, `CueLoopCall(int Deck, CallDirection Direction)`, `MemoryDelete(int Deck)`, `MemorySave(int Deck)`; removes `BeatLoopHalve`/`BeatLoopDouble` (0x51/0x53 now emit `CueLoopCall`).
- Gesture ids (replace `BeatLoopHalve`/`BeatLoopDouble`): `LoopIn = "loop.in"`, `LoopOut = "loop.out"`, `LoopInAdjust = "loop.in.shift"`, `LoopOutAdjust = "loop.out.shift"`, `Reloop = "beatloop.shift"`, `CueLoopCallPrev = "cueloopcall.prev"`, `CueLoopCallNext = "cueloopcall.next"`, `MemoryDelete = "cueloopcall.prev.shift"`, `MemorySave = "cueloopcall.next.shift"`.
- Translator: → `PressLoopIn`, `PressLoopOut`, `ToggleLoopAdjust(deck, LoopEdge.In|Out)`, `Reloop`, `PressCueLoopCall(deck, Previous|Next)`, `DeleteCalledMemory`, `AddMarker`. Origin control ids: new guide controls `deck.loop.in` (label "IN"), `deck.loop.out` ("OUT"); existing `deck.beatloop.toggle`, `deck.beatloop.halve` (relabel "CUE/LOOP CALL ◀"), `deck.beatloop.double` ("CUE/LOOP CALL ▶") — keep these ids so the faceplate drawing still joins.
- Guide results in plain DJ words, one per gesture (copy the Decisions section). If a test requires a tour line per gesture id, add it to `tutorial.json` here.
- LEDs (`ControllerFeedback` subscribes `DeckLoopEditChanged`): loop running → IN and OUT lit (today); pending IN, no loop → IN blinks, OUT off; adjusting an edge → that edge's LED blinks, the other lit. Blink with the same clock and period as the end-of-track PLAY flash (`EndFlashOn`).

- [ ] **Step 1: Write the failing tests**: one mapping test per new note per deck (e.g. `Note0x10OnDeck2Channel_IsLoopInDeck1` → `LoopIn(1)`), `0x51IsCueLoopCallPrevious`, recognizer → gesture id per event, translator table entries for every new id, `ControllerFeedback` `PendingInBlinksInLed` and `AdjustOutBlinksOutLedKeepsInLit`.
- [ ] **Step 2:** Run `dotnet test tests/Sholto.Interface.Controller.Tests`; expect FAIL.
- [ ] **Step 3:** Implement mapping → events → gestures → commands → guide → LEDs.
- [ ] **Step 4:** Run the Controller and Faceplate test projects; expect PASS (the guide coverage test included).
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

### Task B3: Keyboard keys

**Files:** Modify `src/Sholto.Interface.Keyboard/{KeyboardGestureRecognizer,KeyboardGestureIds,KeyboardCommandTranslator}.cs`; tests in `tests/Sholto.Interface.Keyboard.Tests/`.

**Interfaces:** Ids shared with B2 where the FLX4 has the control: `I` → `"loop.in"` → `PressLoopIn`; `O` → `"loop.out"` → `PressLoopOut`; `L` → `"beatloop.shift"` → `Reloop`; `OemOpenBrackets` → `"cueloopcall.prev"` → `PressCueLoopCall(Previous)`; `OemCloseBrackets` → `"cueloopcall.next"` → `PressCueLoopCall(Next)`; `Back` → `"cueloopcall.prev.shift"` → `DeleteCalledMemory`. `M` keeps `"marker.add"` → `AddMarker` (now MEMORY). Shift = deck 2 for all; Ctrl or Alt held → not a gesture. Update the class doc comments.

- [ ] **Step 1: Write the failing tests**: `ShiftOIsLoopOutDeck2`, `OpenBracketIsCallPrevious`, `BackspaceIsDeleteCalledMemory`, `CtrlLIsNotAGesture`, translator sends the commands above.
- [ ] **Step 2–4:** Fail, implement, pass (`dotnet test tests/Sholto.Interface.Keyboard.Tests`).
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

### Task B4: Manual loop in / out, reloop and edge adjust

**Files:**
- Create in `src/Sholto.App/Decks/Loops/`: `IManualLoopControl.cs`, `ManualLoopControl.cs`, `ManualLoopOptions.cs`, `ManualLoopCommandHandlers.cs`
- Create: `src/Sholto.App/Decks/IBeatSnap.cs`, `BeatSnap.cs`
- Modify: `src/Sholto.App/Performance/Platter.cs`, `Performance/PerformanceFactory.cs`, `CoreFactory.cs`, `CoreStack.cs`, `CommandHandlersFactory.cs`, `src/Sholto.Host/SholtoOptions.cs`
- Test: `tests/Sholto.App.Tests/Decks/Loops/ManualLoopControlTests.cs`, `BeatSnapTests.cs`, `PlatterLoopAdjustTests.cs`, options defaults test in `tests/Sholto.Host.Tests`

**Interfaces:**
- Consumes: `IDeckLooping.EngageLoop/ResizeLoop/ActiveLoopStartSec/ActiveLoopEndSec` (A2), `DeckLoopEditChanged`, commands (A1).
- Produces:

```csharp
public interface IBeatSnap
{
    double Nearest(Beatgrid grid, double sec);      // nearest beat; sec unchanged when grid.IsEmpty
    double NextAfter(Beatgrid grid, double sec);    // first beat strictly after sec; sec unchanged when grid.IsEmpty
}
public interface IManualLoopControl
{
    void PressIn(int deck);
    void PressOut(int deck);
    void Reloop(int deck);
    void ToggleAdjust(int deck, LoopEdge edge);
    void MoveEdge(int deck, LoopEdge edge, double sec);   // screen drag; snapped when SnapToBeat
    bool TryAdjust(int deck, int jogDelta);               // true = the jog tick was used
    bool IsAdjusting(int deck);
}
// ManualLoopOptions: get/set properties SnapToBeat = true, MinLengthSec = 0.010, AdjustSecsPerTick = 0.002
```

Behaviour: the Manual loop paragraph of [Decisions](#decisions-what-the-builders-build). `lengthBeats` = whole beats between the snapped edges when both snapped, else null. The jump-back is `session.Transport.SeekRelative(-(end − start))` when the playhead ≥ new end. Remembers each deck's last loop in seconds (from `LoopChanged` with a region, any source) for RELOOP; forgets pending IN, adjust mode and last loop when the deck starts loading. A loop engaged from elsewhere (4 BEAT, pads, saved loop) clears pending IN; the loop ending clears adjust mode. Publishes `DeckLoopEditChanged` on every change of pending IN or adjust edge. `Platter`: `Handle(TurnPlatter)` first calls `TryAdjust` and returns if it was used; `Handle(TouchPlatter)` is ignored while `IsAdjusting`.

- [ ] **Step 1: Write the failing tests** (fake deck with grid 120 BPM, anchor 0, beat = 0.5 s; `RecordingLooping` from A2):
  - `InThenOut_EngagesSnappedLoop`: playhead 10.1 → IN; 12.05 → OUT → `EngageLoop(10.0, 12.0, 4)`.
  - `OutSnapsAtOrBeforeIn_TakesOneBeat`: IN at 10.0, OUT at 10.1 → `EngageLoop(10.0, 10.5, 1)`.
  - `OutBehindPlayhead_JumpsBackOneLength` (Review Focus 1): IN 10.0, OUT at 12.02 → engage (10.0, 12.0) and one seek of −2.0.
  - `OutWithoutIn_DoesNothing`.
  - `NoStems_LeavesNoPendingIn` (Review Focus 4): looping fake refuses (ActiveLoop stays null) → after OUT, last published `PendingInSec == null`.
  - `InWhileLooping_MovesLoopIn`: loop 10–14, playhead 11.02 → `ResizeLoop(11.0, 14.0, 6)`.
  - `OutWhileLooping_ShorterThanMin_Refused` (SnapToBeat off, MinLengthSec 0.010).
  - `Reloop_ReengagesLastLoopAndSeeksToStart`; `Reloop_WhileLooping_SeeksToStart`; `Reloop_AfterNewTrack_DoesNothing`.
  - `AdjustIn_JogMovesEdgeBy2msPerTick`: adjust In, `TryAdjust(0, +5)` → `ResizeLoop(10.010, 14.0, null)`, returns true; `TryAdjust` with no adjust → false.
  - `LoopExit_EndsAdjust`; `SnapOff_UsesRawPlayhead`; `EmptyGrid_UsesRawPlayhead`.
  - `PlatterTurnWhileAdjusting_DoesNotSeekOrScratch`; `ManualLoopOptionsDefaults`.
- [ ] **Step 2:** Run `dotnet test tests/Sholto.App.Tests --filter "ManualLoopControlTests|BeatSnapTests|PlatterLoopAdjustTests"`; expect FAIL.
- [ ] **Step 3:** Implement and wire: construct in `CoreFactory`, expose `CoreStack.ManualLoop`, register the five commands in `CommandHandlersFactory`, hand `IManualLoopControl` to `Platter` via `PerformanceFactory`, register `ManualLoopOptions` in `SholtoOptions`.
- [ ] **Step 4:** Run the filter and the Host options test; expect PASS.
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

### Task B5: Draw memory cues, saved loops, hot cues and the pending loop-in

**Files:**
- Create: `src/Sholto.Interface.MainUI/Controls/WaveformMemoryPainter.cs` (+ `IWaveformMemoryPainter.cs`)
- Modify: `Controls/WaveformControl.cs`, `Controls/WaveformBlitOperation.cs`, `Controls/MinimapControl.cs`, `ViewModels/DeckViewModel.cs`, `ViewModels/MainViewModel.cs`, `Views/DeckView.axaml`
- Test: `tests/Sholto.Interface.MainUI.Tests/` (`DeckViewModelTests`, `Minimap/MinimapControlTests`, new `WaveformMemoryPainterTests.cs`)

**Interfaces:**
- Consumes: `DeckMemoryChanged`, `DeckHotCuesChanged`, `DeckLoopEditChanged` (A1), `WaveformPalette.Cues` (A3).
- Produces: `DeckViewModel.MemoryPoints` (`MemoryPoint[]`), `HotCues` (`HotCue[]`), `PendingLoopInSec` (`double?`), `RunningSavedLoopId` (`int?`: the saved loop whose bounds match the running loop ±1 ms). Styled properties of the same names on `WaveformControl` and `MinimapControl` (minimap: `MemoryPoints`, `HotCues`) replace `MarkerSecs`; `DeckViewModel` stops handling `DeckMarkersChanged`.
- Look: the Screen paragraph of [Decisions](#decisions-what-the-builders-build) and [deck-memory.svg](deck-memory.svg); colours only from `WaveformPalette.Cues` (+ `WithAlpha`), the running loop and pending IN from the existing loop colour. Flags never paint over the playhead.
- Toast (`MainViewModel`): `MarkerAdded` with `IsLoop` → "Saved loop · Deck N · m:ss", else "Memory cue · Deck N · m:ss".

- [ ] **Step 1: Write the failing tests**: `DeckViewModel` maps the three events to the properties (and `RunningSavedLoopId` from `DeckLoopChanged` + points); `WaveformMemoryPainter` returns one flag per visible memory cue at the right x for a given scroll (pure geometry method, e.g. `IReadOnlyList<MemoryMark> Layout(...)`), dims inactive loops; `MinimapControlTests` draws a coloured triangle per memory cue (replace the `MarkerSecs` cases).
- [ ] **Step 2–4:** Fail, implement, pass (`dotnet test tests/Sholto.Interface.MainUI.Tests`).
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

---

## Wave 3

### Task C1: Memory cues and saved loops in the App

**Files:**
- Create in `src/Sholto.App/Decks/MemoryCues/`: `IDeckMemory.cs`, `DeckMemory.cs`, `MemoryCueOptions.cs`, `ActiveLoopArming.cs`, `IActiveLoopArming.cs`, `MemoryCommandHandlers.cs`
- Delete: `src/Sholto.App/Decks/{DeckMarkers,IDeckMarkers}.cs`, `tests/Sholto.App.Tests/Decks/RecordingDeckMarkers.cs`; drop `AddMarker` from `LoopCommandHandlers.cs`; drop `IMarkerService` (`src/Sholto.App.Library/Markers/IMarkerService.cs`, `MarkerService`'s explicit members, `DatabaseStack.Markers`, `FakeMarkerService`) once nothing uses it
- Modify: `Lifecycle/AppLifecycle.cs` (attach `DeckMemory` to `database.MemoryPoints`), `CoreFactory.cs`, `CoreStack.cs` (`Markers` → `Memory`), `CommandHandlersFactory.cs`, `src/Sholto.Host/SholtoOptions.cs`, `tests/Sholto.Architecture.Tests/NoUnobservedFireAndForgetTests.cs` (remove `DeckMarkers.LoadForDeckAsync`)
- Test: `tests/Sholto.App.Tests/Decks/MemoryCues/{DeckMemoryTests,ActiveLoopArmingTests,MemoryCommandHandlersTests}.cs`, options defaults test

**Interfaces:**
- Consumes: `IMemoryPointStore` (B1), `IBeatSnap` (B4), `IDeckLooping.EngageLoop` (A2), A1 types.
- Produces:

```csharp
public interface IDeckMemory
{
    void Attach(IMemoryPointStore store);
    IReadOnlyList<MemoryPoint> PointsOf(int deck);
    void Save(int deck);                        // MEMORY
    void Call(int deck, CallDirection direction);
    void CallPoint(int deck, int id);
    void DeleteCalled(int deck);
    void Update(int deck, MemoryPoint point);   // snaps a moved start/end when SnapToBeat; refuses end <= start
    void Delete(int deck, int id);
    Task ReloadAsync(int deck);                 // re-read the store, publish
}
// MemoryCueOptions: get/set properties SnapToBeat = true, DefaultCueColour = CueColour.Red, DefaultLoopColour = CueColour.Orange, CallToleranceSec = 0.05
```

`DeckMemory` follows `DeckHotCues`: list on `Loaded`, clear on `Loading`/`Idle`/`Failed`, guard every store answer with "is this still the same track", queue writes in order, catch and log every failure, publish `DeckMemoryChanged` after each change. It also calls `session.SetMarkers(memory cue starts)` so `DeckMarkersChanged` and the Bench snapshot keep working. `Save` publishes `MarkerAdded(deck, start, IsLoop)`. `ActiveLoopArming` is an `IFrameTickHandler` at order **51**: for each deck that is playing with no loop running, if its active loop's start lies in (previous frame's playhead, this frame's playhead] and the playhead is before the end, call `EngageLoop(start, end, beats)` (`beats` = the length in grid beats when it is whole within 1 ms, else null). `MemoryCommandHandlers` handles `AddMarker`, `PressCueLoopCall` (loop running → `HalveLoop`/`DoubleLoop`, else `Call`), `DeleteCalledMemory`, `CallMemoryPoint`, `UpdateMemoryPoint`, `DeleteMemoryPoint`.

- [ ] **Step 1: Write the failing tests** (rig like `HotCueRig`, grid 120 BPM):
  - `LoadListsSavedPoints`; `SaveNotLooping_SavesSnappedRedCue` (playhead 10.1 → 10.0, Red); `SaveWhileLooping_SavesOrangeLoop`; `SaveTwiceSameSpot_NoDuplicate` (Review Focus 3); `SameLoopTwice_NoDuplicate`.
  - `TrackChangedDuringSave_PointLandsOnOldTrackOnly` (Review Focus 2).
  - `CallNext_SkipsPointUnderPlayhead` (points 10, 20; playhead 10.02 → seek to 20); `CallPrevious_AtFirstPoint_DoesNothing`; `CallSavedLoop_SeeksAndEngages`; `CallWhilePaused_StaysPaused`.
  - `DeleteCalled_PrefersRunningSavedLoop`, `DeleteCalled_ThenLastCalled`, `DeleteCalled_NothingCalled_DoesNothing` (Review Focus 3).
  - `UpdateActive_ClearsOtherActiveInMemory`; `UpdateMovedLoopEndBeforeStart_Refused`.
  - `PressCueLoopCall_Looping_Halves`; `PressCueLoopCall_NotLooping_CallsPrevious`.
  - `ActiveLoop_EngagesWhenPlayheadCrossesStart`; `ActiveLoop_NotWhenAlreadyInsideAfterExit`; `ActiveLoop_NotWhenPaused`.
  - `MemoryCueOptionsDefaults`.
- [ ] **Step 2:** Run `dotnet test tests/Sholto.App.Tests --filter "DeckMemoryTests|ActiveLoopArmingTests|MemoryCommandHandlersTests"`; expect FAIL.
- [ ] **Step 3:** Implement, wire (`CoreFactory` constructs `DeckMemory` and `ActiveLoopArming`, `CommandHandlersFactory` registers the six commands, `AppLifecycle` attaches, `SholtoOptions` registers), then delete the replaced `DeckMarkers` path.
- [ ] **Step 4:** Run the filter; expect PASS.
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

### Task C2: Memory panel and mouse editing

**Files:**
- Create: `src/Sholto.Interface.MainUI/Views/MemoryPanel.axaml` + `.axaml.cs`, `ViewModels/MemoryPanelViewModel.cs`, `ViewModels/MemoryRowViewModel.cs`, `Themes/MemoryIcons.axaml` (pin, loop, star, delete; registered where `TourIcons.axaml` is), `Controls/MemoryHitTester.cs` (+ `IMemoryHitTester.cs`)
- Modify: `Views/DeckView.axaml`, `Views/DeckView.axaml.cs`, `ViewModels/DeckViewModel.cs`, `Controls/WaveformControl.cs`, `Controls/MinimapControl.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/MemoryPanelViewModelTests.cs`, `MemoryHitTesterTests.cs`

**Interfaces:**
- Consumes: B5's properties and painter geometry; A1 commands, sent through the deck VM's command sender with the MainUI origin.
- Produces: `DeckViewModel.MemoryPanel` (`MemoryPanelViewModel`), `IsMemoryPanelOpen`, `ToggleMemoryPanel()`. `MemoryPanelViewModel.Rows` (sorted by start); row: `Colour`, `IsLoop`, `Position` ("bar.beat", 1-based, from the deck's `FirstDownbeatSec`/`BarPeriodSec`), `Name`, `LengthBeats` (loops), `IsActive`, `IsRunning`; commands `Call`, `Rename(string)`, `SetColour(CueColour)`, `ToggleActive`, `Delete`. `WaveformControl` / `MinimapControl` raise `MemoryPointClicked(int id)`, `MemoryPointDragged(int id, double startSec, double? endSec, bool snap)`, `LoopEdgeDragged(LoopEdge edge, double sec)`, `MemoryPointContextRequested(int id)`; `DeckView.axaml.cs` forwards them to the VM, which sends `CallMemoryPoint` / `UpdateMemoryPoint` / `MoveLoopEdge`. Hit radius 6 px. Plain left-click on empty waveform or minimap does nothing new (the phrase-transitions plan owns Shift-click on the minimap); grid-edit mode keeps every click.
- Look: [deck-memory.svg](deck-memory.svg); the panel slides over the disc exactly like the tune editor and closes on Esc or a backdrop click; icons from `MemoryIcons.axaml`, colours from the `SholtoCue*` brushes; counts in the chip are icon chips.

- [ ] **Step 1: Write the failing tests**: rows sorted; `Position` of 10.0 s at 120 BPM, first downbeat 0 → "6.1"; `Call` sends `CallMemoryPoint(deck, id)`; `Rename("Drop")` sends `UpdateMemoryPoint` with only the name changed; `ToggleActive` on a loop sends `IsActiveLoop = true`; `Delete` sends `DeleteMemoryPoint`; hit tester finds a flag within 6 px and not at 7 px, and prefers a loop handle over a flag at the same x.
- [ ] **Step 2–4:** Fail, implement, pass (`dotnet test tests/Sholto.Interface.MainUI.Tests --filter "MemoryPanelViewModelTests|MemoryHitTesterTests"`).
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

---

## Wave 4

### Task D1: Saved positions follow the beatgrid

**Files:**
- Create in `src/Sholto.App/Decks/MarkerGrid/`: `IMarkerGridMapper.cs`, `MarkerGridMapper.cs`, `IDeckGridFollower.cs`, `DeckGridFollower.cs`
- Modify: `src/Sholto.App/Decks/{IDeckHotCues,DeckHotCues,IDeckCuePoint,DeckCuePoint}.cs` (add `Task ReloadAsync(int deck)`, reusing their `LoadForDeckAsync`), their fakes (`NullDeckHotCues`, `RecordingDeckHotCues`, any `IDeckCuePoint` fake), `CoreFactory.cs`, `CoreStack.cs`, `Lifecycle/AppLifecycle.cs` (attach the follower to `database.MarkerGrid`)
- Test: `tests/Sholto.App.Tests/Decks/MarkerGrid/{MarkerGridMapperTests,DeckGridFollowerTests}.cs`

**Interfaces:**
- Consumes: `IDeckBeatgrid.GridAdjusted` (A2), `IMarkerGridStore` (B1), `IDeckMemory.ReloadAsync` (C1).
- Produces: `double Map(double sec, Beatgrid before, Beatgrid after)`; `DeckGridFollower.Attach(IMarkerGridStore store)`.

The mapping (the one algorithm the signature does not determine):

```text
if before.IsEmpty or after.IsEmpty: return sec
k     = round((sec − before.FirstDownbeatSec) / before.BeatPeriodSec)
bOld  = before.BeatAt(k);   frac = (sec − bOld) / before.BeatPeriodSec
bNew  = after.BeatAt(after.NearestBeatIndex(bOld))
return max(0, bNew + frac · after.BeatPeriodSec)
```

On `GridAdjusted` for a deck with a catalogued track: `RemapAsync(trackId, s => Map(s, before, after))`, then `ReloadAsync` on memory, hot cues and cue point, in that order, all queued behind each other; failures logged, never thrown.

- [ ] **Step 1: Write the failing tests**:
  - `FineNudgeMovesCueWithIt`: 120 BPM, anchor 0 → anchor 0.010; cue 16.0 → 16.010.
  - `WholeBeatNudgeLeavesCueOnTheAudio`: anchor 0 → 0.5; cue 16.0 → 16.0.
  - `BpmEditMovesCueWithItsBeat`: 120 → 121 BPM about anchor 0; cue 16.0 → 15.8678 (±1e-4).
  - `OffBeatCueKeepsItsFraction`: cue 16.25, fine nudge 0.010 → 16.26.
  - `EmptyGridIsIdentity`; `NeverNegative`.
  - `FollowerRemapsThenReloadsAll`; `FollowerIgnoresUncataloguedTrack` (Review Focus 5 with A2's no-event-on-load test).
- [ ] **Step 2–4:** Fail, implement and wire, pass (`dotnet test tests/Sholto.App.Tests --filter "MarkerGridMapperTests|DeckGridFollowerTests"`).
- [ ] **Step 5:** Full suite once, merge, push, PR, merge.

---

## Wave 5

### Task E1: Docs, changelog and pictures

**Files:** `CHANGELOG.md`, `docs/features.md`, `docs/README.md` (keyboard table, guide), `docs/deck.md` and `docs/waveforms.md` where they describe markers, loops or the waveform marks, `README.md` only if a headline changes (it does not, by default), `tools/Sholto.Interface.MainUI.Harness/DocScreenshots/{scenarios.py,compose.py}`, `pictures/*.webp`, `src/Sholto.Interface.MainUI/Tutorial/tutorial.json` if the tour mentions "M drops a marker".

- [ ] **Step 1:** `CHANGELOG.md` under `## Unreleased` → `### New`: manual loop in/out (with IN/OUT ADJUST and RELOOP); saved loops (with the active loop); memory cues with colours and names, called with CUE/LOOP CALL; the memory panel. `### Improved`: hot cues show in their colours on the waveform and overview; saved cues move with the beatgrid when you fix it. DJ words, no class names.
- [ ] **Step 2:** `docs/features.md`: "Playing and mixing" bullets; the "Your DDJ-FLX4" loop-section paragraph (the controls table above, in sentences); the "Keyboard" list (I, O, L, [, ], M, Backspace); remove "drop a marker".
- [ ] **Step 3:** `docs/README.md` keyboard table to match.
- [ ] **Step 4:** Harness scenario `memory` with the demo library: a deck with three memory cues (one named), two saved loops (one active), two hot cues, a running loop and the memory panel open; capture at 2×, crop to the deck, save `pictures/memory-cues.webp`; reference it from `docs/features.md` with a one-line caption. Look at the image before using it.
- [ ] **Step 5:** `dotnet test Sholto.slnx` once (doc tests), merge, push, PR, merge.

---

## Shared files with the parallel plans

The phrase-transitions plan (`docs/phrase-transitions-plan`) and the key-lock plan (`docs/key-lock-plan`) are planned at the same time; their plan files were not yet written when this one was. These files are likely edited by more than one of the three features: `CommandHandlersFactory.cs`, `CoreFactory.cs`, `CoreStack.cs`, `Lifecycle/AppLifecycle.cs`, `SholtoOptions.cs` (+ its defaults test), `Performance/Platter.cs`, `Performance/PerformanceFactory.cs`, `IDeckLooping.cs` / `DeckLooping.cs`, `DdjFlx4Mapping.cs`, `DdjFlx4Options.cs`, `ControllerEvent.cs`, `GestureIds.cs`, `GestureRecognizer.cs`, `GestureCommandTranslator.cs`, `ControllerFeedback.cs`, `ddj-flx4.guide.json`, `tutorial.json`, the three keyboard files, `DeckViewModel.cs`, `DeckView.axaml`, `WaveformControl.cs`, `WaveformBlitOperation.cs`, `MinimapControl.cs`, `Themes/defaults.json`, `SholtoThemeLoader.cs`, `ThemeBrushesFactory.cs`, `SholtoDbContextModelSnapshot.cs` + migrations, `CHANGELOG.md`, `docs/features.md`, `docs/README.md`.

Rules: edits there are additive (new cases, new registrations, new properties); never reorder or reformat. Merge `develop` before starting and before pushing. **Migrations:** if another branch's migration landed first, `dotnet ef migrations remove` yours, merge, and add it again so the snapshot is regenerated; never hand-merge `SholtoDbContextModelSnapshot.cs`. A wave of this plan never runs two tasks on the same shared file; across plans, the dispatcher serialises any two tasks that own the same shared file.

## Interplay with phrase transitions and key lock

- **Active loop vs a queued transition.** A loop on either deck breaks the magnet lock (`MagnetSnap.cs:60`) and so cancels a transition. `ActiveLoopArming` must not engage on a deck that is in an armed or running transition. Whichever of C1 and the transition conductor lands second adds that check (the conductor exposes "deck in a transition"; arming asks it).
- **Two kinds of anchoring, on purpose.** Transition plans are stored in bars and follow downbeat relabels; memory points are stored in seconds and follow only sub-beat corrections (D1). Both are right for what they mark.
- **Screen.** Transitions draw windows/brackets and use Shift-click on the minimap; memory uses top/bottom edge glyphs and plain clicks on its own glyphs only. Draw transition overlays above memory glyphs.
- **Inputs.** Transitions take Shift + PLAY, the PAD FX2 page, SMART FADER and **T**; this plan takes only the loop section and I, O, L, [, ], M, Backspace.
- **Storage.** Transitions add their own table; `MarkerLink` and `MarkerKind.In/Out` stay dormant here (removing them is separate).
- **Key lock.** Loop regions are source-sample positions and memory points are track seconds, so a time-stretcher does not move them; the stretcher must keep `StemMixDataProvider.SetLoop` / `BuildLoopTail` wrapping in source samples. If key lock changes `Platter` or scratch routing, `TryAdjust` stays the first thing `TurnPlatter` checks.

## Checks that need the maintainer's decks (desktop only)

| # | Check | Pass |
|---|---|---|
| 1 | MIDI capture of IN, OUT, Shift+IN, Shift+OUT, Shift+4 BEAT/EXIT, Shift+◀, Shift+▶, both decks | Notes 0x10 0x11 0x4C 0x4E 0x50 0x3E 0x3D (else fix `DdjFlx4Options`) |
| 2 | IN / OUT LEDs | IN blinks when pending; edge blinks in ADJUST |
| 3 | Manual loop seam, snapped and unsnapped | No click at the wrap |
| 4 | Jog in IN/OUT ADJUST | Fine, even movement; no scratch |
| 5 | Active loop | Engages when playback reaches it |
| 6 | Real library | Old M markers show red; hot cues in colour |
| 7 | Fine-nudge a grid, reload the track | Cues stayed on their kicks |
| 8 | `Bench phrases` on the labelled set | Still reads the Memory labels |

## Findings (from planning)

- **The FLX4's IN, OUT, Shift chords and the CUE/LOOP CALL Shift layer send MIDI Sholto ignores.** `DdjFlx4Mapping.cs` drives the IN/OUT LEDs (`LoopInLightNote`/`LoopOutLightNote` 0x10/0x11) but never reads those notes; 0x51/0x53 (CUE/LOOP CALL ◀ ▶) are mapped as ½×/2× only. Note numbers here come from Mixxx's `Pioneer-DDJ-FLX4.midi.xml` and are not captured on the maintainer's unit.
- **Hot cues already show on the waveform, but as plain memory markers.** `MarkerService.ListPositionsAsync` returns every kind except `Cue`, so hot cues and `M` markers draw identically; `DeckHotCuesChanged` reaches only the controller LEDs.
- **`M` markers are the phrasing bench's ground truth.** `LabelledTrackReader` reads `Kind = 'Memory'` rows as section-change labels (`tools/Sholto.Interface.Bench/Phrases/PhrasesCommand.cs:43`). Saved loops use kind `Loop`, so they do not pollute the labels; memory cues the DJ sets for other reasons will.
- **A nudge moves the running loop by the full delta, including whole-beat nudges** (`DeckBeatgrid.NudgeGrid` → `DeckLooping.ShiftLoop`): deliberate, it fixes a loop that landed on beat 2. Saved positions use the nearest-beat mapping instead (D1).
- **Loops (beat, manual, saved) need stems** (`DeckLooping.EnableBeatLoop`: "stems not loaded — ignored"); without the stem worker none of them engage.
- **No global quantize switch exists**; each area has its own `SnapToBeat` option (`HotCueOptions`, `CuePointOptions`). This plan follows that.
