# Sholto — project guide for Claude

Sholto is a 2-deck DJ application: .NET 10 + AvaloniaUI 12, targeting the Pioneer
DDJ-FLX4 controller, running on 64-bit Linux (PipeWire/OSS audio).
Local library, offline analysis, no cloud. Linux is the only supported system: the Windows code is
parked on branch `park/windows`. Separate-speaker master routing (`PipeWireRouter`) needs PipeWire.

## Privacy

Never write the owner's or any contributor's personal name anywhere in this repository or on GitHub: code, comments, tests, docs, plans, CHANGELOG, commit messages, branch names, PR titles and bodies. Say 'the maintainer' (decisions, approvals, hardware) or 'the DJ' (how the app is used).

GitHub checks this on every pull request: the `privacy` workflow (`.github/workflows/privacy.yml`, since #282) fails when added lines, new file names, commit messages, or the PR title or body contain personal details. It is a safety net: names are only caught when the `SHOLTO_PRIVATE_TERMS` secret is set, and it is not a required check, so follow the rule yourself. See "Personal details check" in `docs/developers.md`.

## Repository layout

`Sholto.slnx` builds src, tools and tests; the app project also builds standalone.

| Project | Role |
|---|---|
| `src/Sholto.Host` | The exe (`WinExe`, assembly `Sholto.dll`) and composition root: `Program`, `SholtoStartup`, `AppStackFactory` and the `*StackFactory`s build everything; `SholtoOptions` registers the options. References every other `src/` project. |
| `src/Sholto.Interface.MainUI` | Avalonia UI **library** (not an exe): `Views/` (`.axaml` + `.axaml.cs`), `ViewModels/`, custom-drawn `Controls/`, `Theming/`, `Themes/`. |
| `src/Sholto.Data` | The bus: Commands, Queries, Events, `IAppThread`, `IFrameClock`. References nothing. |
| `src/Sholto.Music` | Music rules two or more layers use: `CommonTime`, `BarGrid`, `BeatRate`, `CamelotPosition`. Pure values, no state. References nothing. |
| `src/Sholto.App` | Headless core: decks (`DeckSession`), command handlers, mixer, Glance search, cue routing; the per-area `*Options` (`ScratchOptions`, `MagnetismOptions`, `GlanceOptions`). |
| `src/Sholto.App.Audio` | Decoding + playback. NAudio/NLayer/SoundFlow. `AudioFileDecoder.TargetSampleRate` = `EngineAudio.SampleRate` (48000, defined in `Sholto.App.Analysis`). Also owns per-deck track-lifetime state such as `TrackAnalysis`, the results bag a deck holds for the life of a loaded track; `TrackAnalysis` fires per-type events (see below). |
| `src/Sholto.App.Analysis` | Analysis domain + orchestration — the analysers that fill `TrackAnalysis`. |
| `src/Sholto.App.Storage` | EF Core + SQLite persistence, caches, crates, markers, tags. |
| `src/Sholto.App.Settings` | Settings store interface and keys (`ISettingsStore`, `SettingsKeys`); implemented in Storage. |
| `src/Sholto.Interface.Controller` | DDJ-FLX4 HID/MIDI input and output. |
| `src/Sholto.Interface.Controller.Mappings` | Controller gesture→Command mappings (`DdjFlx4/`, `PioneerDdj/`, `HerculesDj/` and `NumarkDj/` with one options folder per experimental device, `Shared/`, `ControllerMappingCatalog`). |
| `src/Sholto.Interface.Keyboard` | Keyboard gestures and their translation to Commands. |
| `src/Sholto.App.Library` | Library/file metadata (z440.atl.core tag reading). |
| `src/Sholto.App.Dsp` | Shared DSP primitives: crossover frequencies, crossfade curve. |
| `src/Sholto.App.ExternalTools` | Boundary to the ffmpeg and stem-worker (`sholto-stems`) subprocesses. |
| `src/Sholto.App.GpuPack` | The GPU pack pins (`gpu-pack.json`, embedded) and `GpuPackFolder`, shared by the installer, the stem worker and the beat tracker. References nothing. |
| `src/Sholto.App.Setup` | The installer's logic: every step behind an interface (apt, GPU pack, real-time group, app-menu entry, releases) and the one `SetupFlow`; `SetupOptions`. |
| `src/Sholto.Setup` | The installer exe, `sholto-setup`: command line and composition root. |
| `src/Sholto.Interface.Faceplate` | On-screen controller guide; joined to `Sholto.Interface.Controller` by gesture name only. |
| `src/Sholto.Interface.Faceplate.Devices` | Per-device faceplate layouts (`DdjFlx4/`). |
| `tools/Sholto.Interface.Bench` | Dev-only headless interface (no Avalonia, no MainUI): renders decks to WAV, measures it, runs scripted scan/gesture/midi scenarios as Commands on the bus (`render`, `measure`, `state`, `headless`, `latency`). |
| `tools/Sholto.Interface.MainUI.Harness` | Dev-only MainUI test harness: drives the real window with no screen via Avalonia.Headless (`ui`, `screenshot`). Run: `dotnet run --project tools/Sholto.Interface.MainUI.Harness -- ui --scenario x.json`. |
| `tests/` | 22 test projects plus the `Sholto.TestSupport*` helper libraries. |

## Build / run / test

```bash
# from the repo root (the main checkout or any worktree)
dotnet build src/Sholto.Host/Sholto.Host.csproj -nologo      # build (also builds refs)
dotnet run   --project src/Sholto.Host/Sholto.Host.csproj    # build + run (same as `just run`)
dotnet run   --project src/Sholto.Host/Sholto.Host.csproj --no-build   # run last build
```

`src/Sholto.Interface.MainUI` is a library; it cannot be run. Tests: `dotnet test --solution Sholto.slnx`
(or `just test`) runs every test project; one project: `dotnet test --project tests/<name>`. Tests are xUnit v3 on
Microsoft.Testing.Platform (`global.json` opts `dotnet test` into it), so VSTest switches do not work: filter with
`--filter-trait` / `--filter-not-trait "Category=Timing"` / `--filter-class`, not `--filter`; no `--nologo`, `-m` or
VSTest's hang timeout (use `--hangdump`); coverage is `just coverage`.

### ⚠️ The dll-not-rebuilding trap (read this before trusting a screenshot)

Symptom seen repeatedly: `dotnet build` prints **"Build succeeded"** but the compiled
dll is **not actually updated**, so the running app shows *old* behaviour. Whole
debugging sessions have been wasted testing a stale binary — especially with
`--no-build`, and especially for `.axaml` changes (Avalonia bakes XAML into the
assembly at compile time).

The main cause: **an app instance was still running / holding the dll when you built.**

**Always do this:**

1. **Stop the instance you started before building** (see below; never one you did not start).
2. **Verify the dll timestamp advanced after every build:**
   ```bash
   stat -c '%y' src/Sholto.Host/bin/Debug/net10.0/Sholto.dll
   ```
   If the timestamp did not move, the build was a no-op — rebuild (run `dotnet build`
   on its own, not buried in a `;`-chain), and if still stale, `touch` the changed
   file or `dotnet build --no-incremental`.
3. Only then `dotnet run --no-build`.

Do not conclude anything from a screenshot until you've confirmed the dll is fresh.

### Killing instances safely

Kill only PIDs you started: record the PID at launch (`src/Sholto.Host/bin/Debug/net10.0/Sholto & APP=$!`)
and `kill $APP` later. Never kill an instance you did not start — it may be the user's own running app
(`pkill -9 -f "Sholto.dll"` once killed it). To see what is running: `pgrep -af "Sholto.dll"`.
`ps` will still show `MSBuild.dll` / `VBCSCompiler` daemons — those are the build
server, leave them. `pkill -f "Sholto.Interface.MainUI"` self-matches the launching command and exits 144 — avoid it.

## Seeing the app on screen (headless verification)

The app window is titled **`Sholto`** and often sits on a **second monitor** (x offset
> 1920). `gnome-screenshot -w` captures the *focused* window, which is usually the
terminal — unreliable. Capture the app **by its geometry** instead:

```bash
IFS=, read x y w h <<< "$(wmctrl -lG | awk '/[[:space:]]Sholto$/{print $3","$4","$5","$6}')"
ffmpeg -y -f x11grab -video_size ${w}x${h} -i :0.0+${x},${y} -frames:v 1 shot.png -loglevel error
```
Launch with `src/Sholto.Host/bin/Debug/net10.0/Sholto` (or `just run`). `wmctrl -lG` geometry excludes the menu/title bar. Then Read `shot.png`. (`ffmpeg` is the only image tool installed — no ImageMagick/scrot.)
X11, `DISPLAY=:0`. To bring the app forward: `wmctrl -i -a <id>` (id from `wmctrl -l`).
Audio goes to the DDJ-FLX4 over OSS when it is connected, so to prove sound record that sink's monitor (`pactl list sinks short` to find it), not the default sink. `xdotool` is not installed; python3 python-xlib (`Xlib.ext.xtest`) can send keys.

## Analysis pipeline (event-driven)

`Sholto.App.Audio/Loading/TrackAnalysis.cs` fires a **typed event per analysis stage**, then a
generic `AnyReady`. UI ViewModels subscribe to only the events they depend on and
re-notify just the affected bindings (cause→effect is explicit):

`BasicReady` (peaks, BPM, downbeats) · `KeyReady` · `StemsReady`
(the stem worker) · `VocalRegionsReady`.

Song sections: built-in beat tracker (`Sholto.App.BeatTracking`, the Beat This! network in C#) beats/downbeats → `BasicReady` → `DeckSession` builds sections via
`SectionLayoutFactory` (`Sholto.App/Decks/`) using `PhraseSectionAnalyzer` (`Sholto.App.Analysis/Analyzers/Segments/`, an in-house
heuristic) → `PhraseGrid` + `SongSection` list → `DeckSectionsChanged` (`Sholto.Data`)
→ minimap. `SongSegmentsReady` / `SongSegmentAnalyzer` no longer exist.

Glossary: **beat** = one pulse; **bar** = 4 beats; **downbeat** = beat 1 of a bar;
**phrase** = 8/16/32 bars (grid offset by a per-track `PhaseBar`, 0–7 bars after the first downbeat, estimated by `PhraseSectionAnalyzer`); **section** =
a labelled run of whole bars (intro/build/drop/…).

Beat detection is in process (`Sholto.App.BeatTracking`: an independent C# implementation of the Beat This! network, MIT weights in `models/beat-this-final0.sbm`, downloaded on first use if missing; it runs on CUDA through ONNX Runtime, from `models/beat-this-final0.onnx`, when the GPU pack loads, with the C# network as the automatic fallback). Stems come from the bundled `sholto-stems` worker (`src/Sholto.StemWorker`: htdemucs through ONNX Runtime, CUDA when the optional GPU pack is installed, CPU otherwise). It sits beside the Sholto executable, downloads Meta's weights on first use (never bundled or hosted), and its absence degrades gracefully.

## Storage gotchas (`Sholto.App.Storage`)

- **Guids are stored lowercase TEXT.** `LowercaseGuidConverter` + matching
  `ConfigureConventions` — a case mismatch silently breaks lookups (this caused
  "analysis lost between restarts").
- **WAL + busy_timeout** via `SqlitePragmaInterceptor`; do **not** use `Cache=Shared`
  (it reintroduced lock contention). Concurrent analysis writers were verified 20/20.
- DB lives at `~/.local/share/sholto/library.db`. Migrations auto-apply on startup;
  The pre-EF raw-SQL schema and its one-shot migration were removed 2026-09-11:
  no released build ever wrote one (EF was present in the first commit).

## UI / rendering notes

- Avalonia is **single-UI-thread**; heavy visuals use a background-compute → post
  pattern (peaks, EQ powers computed off-thread, drawn on the render thread).
- Custom `Control`s draw in `Render(DrawingContext)` with `MeasureOverride` for size;
  invalidate via `AffectsRender<T>(prop)` or `InvalidateVisual()`. Prefer plain
  `DrawingContext` primitives over `ICustomDrawOperation`/Skia leases — the Skia custom
  op has repeatedly failed to composite in nested layouts.
- **Grid does not clip children to their cell**, and z-order = declaration order — a
  later sibling paints over an earlier one even across rows. Watch for overlap when a
  control "renders" (bounds valid, `IsEffectivelyVisible` true) but isn't visible.
- Theme colours come through `{DynamicResource Sholto…}` (see `MainWindow.axaml`
  resources), swapped at runtime on theme change. Use DynamicResource, not `$parent`
  traversal (goes stale under Fluent hover/menu state).
- Runtime layout tree is inspectable with DevTools (F12) via `AvaloniaUI.DiagnosticsSupport`.

## Runtime environment

- Music library lives on an NTFS drive that is not always mounted. If logs say
  `music dir not reachable: /media/s/Data/Music/`, mount without sudo:
  ```bash
  udisksctl mount -b /dev/sda2
  ```
- Load a track via keys `1`/`2` (send selected → deck) or the FLX4 LOAD button.
  Double-clicking a track re-runs analysis.

## Code conventions

- No statics except extension methods and what the language or a framework forces (`Main`, `const`, Avalonia property registrations, EF migrations). Collaborators come in through constructors; anything built once comes from an injected factory instance, built at a composition root. Call sites never pass raw recipe arguments; a factory names the recipe (e.g. `BeatgridFactory.None()`).
- Interfaces are for collaborators: services, factories, stores, painters, anything with behaviour a caller might substitute. Plain data and presentation types (view models, models, records, DTOs, POCOs) get no interface; inject and bind them as concrete types.
- Prefer primary constructors: `public sealed class TagService(IDbContextFactory<SholtoDbContext> factory, TagNameNormalizer normalizer)` with `private readonly IDbContextFactory<SholtoDbContext> _factory = factory;`. Members use the `_field`, never the bare parameter (avoids the CS9124 capture-plus-store shape).
- Do not use a primary constructor for: constructors with logic beyond assignment, classes with several constructors, private constructors, XAML-created controls, EF `DbContext`/converters.
- One top-level type per file, named for the type.
- Analyzers vs analysis stages: an analyzer (`I*Analyzer`, extends the empty marker `IAnalyzer`, in `Sholto.App.Analysis/Analyzers/<Thing>/`) computes one result itself. An analysis stage (`*AnalysisStage`, in `Sholto.App.Analysis/Stages/`) is a composite that runs several analyzers and external-tool steps in a fixed order — e.g. `BasicAnalysisStage` (beats + waveform peaks + beatgrid), `StemAnalysisStage` (stem worker + stem peaks + vocal regions). The interface differs: `StemAnalysisStage` implements `IStemStage`, which extends `IAnalysisStage<TResult>` (`IsAvailable` + `RunAsync`); `BasicAnalysisStage` implements `IAnalysisProvider`, because it is the compute tier of the basic-analysis provider chain (caches and backfills wrap it). A composite of analyzers is always named `...AnalysisStage`, never `...Analyzer`. `IAnalysisStep` is different again: one external-tool process (the stem worker).
- Tunable values go in options, not magic numbers. Extract anything a DJ or developer might plausibly change — timings, durations, thresholds, limits, capacities — or any constant duplicated in two places, into the options class for its area (e.g. `ScratchOptions`, `MagnetismOptions`, `GlanceOptions`), or a new one, one type per file, each default equal to today's value. Register it in `SholtoOptions` (`Sholto.Host`).
- Leave as `const`: maths constants, sentinels and guards, format or protocol facts (MIDI notes, buffer layouts), layout pixels in XAML, and theme colours (those belong in theme JSON).
- A class takes `IOptions<XOptions>` in its constructor and reads `.Value` once there, into a field. Never read options per frame or per sample, and never on the audio thread.
- Add a test that pins each options class's default values.
- In new code, reach for an option before a magic number.

### Architecture: Interface / Data / App

Three layers by package name, plus the pure rules in `Sholto.Music`: `Sholto.Interface.*` (UI, controller, keyboard, faceplate) · `Sholto.Data` (the bus) · `Sholto.App.*` (headless core; no Avalonia). Full layer map, per-layer pages and the diagram: [docs/architecture/README.md](docs/architecture/README.md).

- Dependency rule: `Interface.*` → `Data` + `Music` only; `App.*` → `Data` + `Music` + its own sub-projects; `Data` and `Music` → nothing. Only `Sholto.Host` (the exe and composition root: `SholtoStartup`, `AppStackFactory`) references everything. `tests/Sholto.Architecture.Tests` enforces it.
- `Sholto.Data` carries exactly three message kinds, all strongly typed `readonly record struct`s: Commands in ("do this", no result); Queries in ("I want to know", typed result to the caller, never changes state); Events out ("this thing happened"; interfaces subscribe opt-in; state events replay their last value to late subscribers, facts don't).
- `Sholto.Music` takes a rule only when two layers already use it and every copy agrees: values in, values out, no state, settings or DSP. Facts the App owns still travel as Events ([music-rules.md](docs/architecture/music-rules.md)).
- Gestures exist only inside an interface: its mapping from buttons/keys (or on-screen buttons) to the Command intended. Modifiers like Shift and platter-touch stay inside the interface.
- The App is the only source of truth for domain state (incl. cue, master-cue, pad page, Inspect mode). Interfaces may keep transient caches built from Events. Presentation state (overlay open, typed text, hover) stays in MainUI.
- Feedback translation (events → LEDs/MIDI) lives in each interface's output side.
- Threading: one app thread = the UI thread, lent to the App via `IAppThread` and `IFrameClock` (defined in `Sholto.Data`, implemented by MainUI over Avalonia's dispatcher/timer). App code assumes a single thread and takes no locks; each interface marshals its own input onto the app thread; the audio callback stays on its own thread; Bench uses an immediate `IAppThread` and a manual clock.

### Colours and theming

- No colour literals in code or XAML: no `"#RRGGBB"`/`"#AARRGGBB"` strings, no `Color.Parse`, no `Color.FromRgb/FromArgb` with literal values, no hex brushes in `.axaml`. Every colour comes from the theme.
- Themes are JSON: bundled in `src/Sholto.Interface.MainUI/Themes/*.json` (AvaloniaResource), user themes in `~/.config/sholto/themes/`. `SholtoThemeLoader` parses them into `SholtoTheme`; the schema is documented in its doc comment — update that comment when adding a key.
- Lookup order for a colour: the theme's JSON → the bundled `Themes/defaults.json` (non-derivable defaults) → derivation from the theme's core colours (`WaveformPaletteFactory`, `MinimapPaletteFactory`). New keys are optional and get their default in `defaults.json`, so existing user themes keep working; don't add values to every bundled theme.
- Named waveform presets live in the fixed catalogue `Themes/waveform-presets.json`; themes refer to a preset by name.
- In XAML use `{DynamicResource Sholto…}` brushes published from the current theme (MainWindow applies the theme to its own `Resources`). In controls, take colours from the bound palette (`Palette` StyledProperty); a control created from XAML draws nothing until its palette arrives — no hardcoded fallback palette.
- Alpha variations of a theme colour are applied in code (`WithAlpha`), not stored as separate keys.
- Exception: drawings of physical hardware (e.g. `DdjFlx4Layout.axaml`, the Pioneer controller) are not theme data.

## Where work runs

- **All development work runs in cloud sessions**: builds, tests, refactors, fixes. They are
  launched from a stub on the desktop with `claude --cloud`.
- A cloud session starts from `origin/develop`, commits as it goes and pushes its own `claude/*`
  branch (the one exception to `<type>/<topic>` naming). It never pushes `develop` or `main` and
  never opens or merges PRs.
- The desktop agent takes that branch through the PR flow in Git conventions below: it opens the
  PR into `develop` and merges it itself (`--merge --delete-branch`). Anything into `main` still
  waits for the maintainer.
- Cloud builders run the full test suite once, at the end, before their final push (never between
  steps), and put the pass/fail counts in the commit body. This is the gate, because CI runs only
  before `main`.
- The desktop does only what needs the maintainer's PC: the live music library and its data, audio
  hardware and the DDJ-FLX4 controller.

**Before your final push** (every builder, cloud or local), in this order:

1. `CHANGELOG.md` line under `## Unreleased` for any user-visible change ([Releases and the changelog](#releases-and-the-changelog)).
2. README and docs updated ([Keep the README and docs in sync](#keep-the-readme-and-docs-in-sync)); run the `ship-feature` skill, which covers steps 1, 2 and the merge and delete below.
3. Full test suite once, pass/fail counts in the commit body (above).
4. Merge the latest `develop` in, then merge your branch into `develop` (or the feature branch you were given) ([Git conventions](#git-conventions)).

**After your PR merges**, try once to delete your branch (`gh api -X DELETE repos/freedomfirst26/sholto/git/refs/heads/<branch>`). If the proxy refuses, stop: never commit anything to a branch after its PR is merged (no `BLOCKED.md`, no note), because that leaves it one commit ahead of `develop` and looks unmerged. The desktop deletes merged branches.

## Shipping a feature (ship-feature)

Every builder runs the `ship-feature` skill (`.claude/skills/ship-feature/SKILL.md`) when it ships a change.

- Changelog: `CHANGELOG.md`, under `## Unreleased`, headings New / Improved / Fixed / Housekeeping.
- Features: `README.md` `## Features` table: extend the new feature's area row by a few words, or add a row for a new area; the full bullet goes in `docs/features.md`.
- Base branch: `develop`. Merge: PR via `gh api` (cloud) or `gh pr merge --merge` (local), merge commit.
- Delete your branch once after the merge; if refused, stop. Never commit to a branch after its PR is merged.

## Git conventions

- Remote `origin` = `git@github-freedomfirst26:freedomfirst26/sholto.git` (SSH host
  alias `github-freedomfirst26`); commit identity `freedomfirst26`.
- **Do NOT add a Claude co-author trailer to commits.**
- Branch model:
  - `main` = released code only. `develop` = integration branch and the default branch.
  - Work branches (`<type>/<topic>`) are cut from `develop` and land on it by PR, with no CI wait (`develop` has no required check).
    The maintainer does not review or merge PRs into `develop`: the agent opens the PR itself and merges it itself.
  - A release promotes `develop` to `main` directly; `develop` is never deleted. `release/vX.Y.Z` is cut from `develop`
    only when the maintainer asks; `hotfix/vX.Y.Z` is cut from `main` for urgent fixes only.
- **Agents never push to `main` or tag a final release.** Agents push their work branch,
  open a PR into `develop` (`gh pr create -R freedomfirst26/sholto --base develop`), merge it
  themselves straight away (`gh pr merge --merge --delete-branch`) and remove their worktree.
  No CI wait, nothing waits on the maintainer.
  The only exception is anything into `main` (release promote, hotfix): that stays a PR that
  The maintainer merges; agents print the commands and stop.
- **Delete branches once merged.** After a PR into `develop` merges, delete its branch: remote with `gh pr merge --delete-branch` (or `gh api -X DELETE repos/freedomfirst26/sholto/git/refs/heads/<branch>`), then the local branch and worktree. Never delete a branch that has an open PR.
- **Plans live on feature branches, never on `develop`.** Plans, specs and test-run logs live only on the feature branch that does the work (e.g. `docs/plans/<feature>/` on that branch). Remove them before the branch merges into `develop`; `develop` and `main` never carry plans. A builder whose plan is on another branch reads it with `git show origin/<branch>:<path>`.
- **CI runs only before `main`**: on pushes to `release/**` and on the PR into `main`. It does not run
  for PRs into `develop` or pushes to `develop` and work branches. Anyone may run it by hand when a
  change is risky: `gh workflow run ci.yml --ref <branch>`.
- Compile and test in your own cloud session instead of pushing to CI to find compile errors. Desktop
  agents must not push repeatedly to test.

## Keep the README and docs in sync

`README.md` is a short landing page that sells Sholto to a **non-technical Linux user**:
hero image, install steps, feature pictures with one-line captions, licence, links. The
detail lives in `docs/`: the full feature list in `docs/features.md`, install and
dependencies in `docs/install.md`, the on-screen guide and keyboard table in
`docs/README.md`, developer material in `docs/developers.md`. Treat them as part of
the change, not an afterthought:

- **Added or changed a user-facing feature?** Add/adjust its bullet in the right
  section of `docs/features.md` (and the **Keyboard** / **Your DDJ-FLX4** lists there,
  and the guide's keyboard table, if it has a shortcut or control), in plain language
  a layman understands. Also mention it in `README.md`: extend its area's row in the `## Features`
  table by a few words, or add a row for a new area (see [Shipping a feature](#shipping-a-feature-ship-feature)).
- **Added a new external dependency** — a system package, a CLI tool the app shells
  out to, or a runtime the user must install? Add it to **What it needs** in
  `docs/install.md`, marked **required** or **optional** (state what's lost
  without it), *and* to `SetupOptions` and `IRuntimeDependencies` (`Sholto.App.Setup`), which
  `sholto-setup` installs from.

Do it in the same commit that adds the feature/dependency. Don't overclaim —
only list formats/features that actually work (e.g. the decoder strategies in
`Sholto.App.Audio` define which audio formats are really supported).

README/docs screenshots (`pictures/*.webp`) are captured with the MainUI harness, not
by hand — see "Documentation screenshots" in `docs/developers.md`.

**New or changed feature with a visual element** (a control, overlay, view or visible
style change)? Screenshot it in the same change:

- Add or extend a scenario in `tools/Sholto.Interface.MainUI.Harness/DocScreenshots/`
  (`scenarios.py`, `compose.py`) and run `capture.sh`, so the shot can be re-taken after
  theme changes. Never capture by hand; use the made-up demo library, never the real
  music library or real file paths.
- 2× scale, cropped to the element, plus one in-context shot if it helps. Save as WebP
  in `pictures/`.
- Reference it from the relevant `docs/*.md` page with a one-line caption; add it to
  `README.md` only if it's a headline feature.
- Look at every image before using it.

## Working docs

Living plan/spec for this app: `~/.claude/plans/sholto.md` (single file — append, don't
create new dated files). Capture substantive findings there as they surface.

## Branch docs

This project keeps one markdown document per branch, at
`~/.claude/branches/<project>-<branch with "/" replaced by "-">.md`, in Claude's home
folder — not inside the repository — created when the branch is created. It lives outside
the repo because it is working state, not a project artifact: keeping it out keeps `git
status` and review diffs clean instead of polluting them. It has four required sections,
in order:

1. **Gist** — what the branch changes, why, and what is explicitly out of scope.
2. **Acceptance criteria** — a checklist, where each item is checkable by someone else
   rather than a judgement call.
3. **Findings** — what was learned doing the work, with file:line and numbers, written
   so each finding stands alone without the surrounding conversation.
4. **Open / not done** — what remains, and what is blocked on the owner.

Associated artifacts — proof WAVs, before/after measurements, profiling output — are
listed in the doc with their paths, so the evidence for a claim stays findable.

This is distinct from `~/.claude/plans/sholto.md`, the long-running plan spanning branches,
and from `TODO.md`, the product/feature backlog.

Branch names follow `<type>/<short-kebab-topic>`, using the same type prefixes as
commit subjects: `feat`, `fix`, `refactor`, `docs`.

## Releases and the changelog

A release is a `v*` tag on `main`; it contains every commit since the previous final tag.
Notes are hand-written in `CHANGELOG.md` (Keep a Changelog style), not auto-generated.

**Every user-visible change updates `CHANGELOG.md` in the same change**, under
`## Unreleased`, in one of `### New`, `### Improved`, `### Fixed`,
`### Housekeeping`. Write for a DJ, not a developer: what changed at the decks,
one or two lines, no class or file names. Internal-only refactors don't get a line.

**Release flow** (the maintainer merges into `main` and tags the final release; agents never do). Details: `.claude/commands/release.md`.

1. **Cut the changelog on `develop`** (CI switched on first): rename `## Unreleased` to `## vX.Y.Z — YYYY-MM-DD`
   with a fresh empty `## Unreleased` above, landed by PR. Tag `vX.Y.Z-rc.1` on it; `release.yml` builds it as a
   prerelease (the website is not published) and reuses the `## vX.Y.Z` notes.
2. **Test the RC on the maintainer's decks.** Fixes land on `develop` by PR; each gets a new tag (`-rc.2`, ...).
3. **Promote:** PR `develop` -> `main`, `build-and-test` and `privacy` both green, merged with a **merge commit**
   (never squash, never deleting `develop`). Tag `vX.Y.Z` on the merge commit and push it; `git diff vX.Y.Z-rc.N vX.Y.Z`
   must be empty. `release.yml` rejects a final tag not on `origin/main`.
4. **After:** the last job of `release.yml` starts `pages.yml` on `main`, so the website publishes itself; check that run went green
   (by hand if it did not start: `gh workflow run pages.yml --ref main`). Merge `main` back into `develop`.
5. **Hotfix:** `hotfix/vX.Y.Z` from `main`, PR to `main` (merge commit), tag, then merge `main` into `develop`.

`.github/workflows/release.yml` fires on the tag: it publishes a self-contained single-file
linux-x64 build (`Sholto`, `sholto-stems`, the installer `sholto-setup`, the MCP bridge `sholto-mcp`, `models/`, README + LICENSE +
THIRD-PARTY-NOTICES + docs/license.md into `sholto-vX.Y.Z-linux-x64.tar.gz`), also as a version-less alias
(`sholto-linux-x64.tar.gz`), extracts the `## vX.Y.Z` section from `CHANGELOG.md` as the release
body, and creates the GitHub Release with the archive and the standalone installer
(`sholto-setup-linux-x64`) attached. The archive carries no install scripts;
`get-sholto.sh` (the `curl | bash` bootstrap) and `install.sh` (build from source) are the only ones left. If the section is missing it warns
and falls back to GitHub's auto-generated commit list.

Versioning: pre-1.0 semver. Bump the minor for new features, the patch for a
fixes-only release. Nothing else in the repo carries the version — the tag is
the source of truth.

## graphify

The Graphify MCP server (`graphify`, registered locally: `python -m graphify.serve graphify-out/graph.json`) is the one query path; do not use the `graphify` CLI query/path/explain commands.

- When the graphify MCP tools are available (`query_graph`, `get_node`, `get_neighbors`, `get_community`, `god_nodes`, `shortest_path`, `get_section`), call `query_graph` before the first grep or source read for a codebase question, then read only the files it names. Put this rule in every subagent prompt that explores code.
- When the tools are not available (fresh clones, cloud sessions: `graphify-out/` is gitignored), use grep as usual.
- After modifying code, if `graphify-out/graph.json` exists, run `graphify update .` to keep the graph current (AST-only, no API cost).
- A committed graphify-out/graph.json is rewritten whole on every build, so a large diff to it in a pull request is expected. Do not flag it as churn.
