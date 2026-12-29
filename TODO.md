# Sholto — TODO

## Todo

- [x] **Reset stem volumes when a new track is loaded.** Loading a new track into a deck should
      bring the stems back up and reset the stem volumes to their defaults, so stem levels/mutes
      from the previous track don't carry over onto the new one.

- [ ] **MCP activity indicator.** When something is communicating with Sholto via MCP, show a
      little robot icon in the top right of the window; gray it out (disabled) when there is no
      MCP activity, so you can see at a glance that the AI connection is live and when it's idle.

- [ ] **Document how to register Sholto's MCP server with non-Claude-Code clients.** The MCP docs
      (`docs/developers.md` ▸ "Driving Sholto from Claude Code") only cover Claude Code. Add brief
      instructions for other MCP clients — e.g. the opencode `mcp` config entry pointing at
      `~/.local/share/sholto/mcp/sholto-mcp` — so any client can connect, not just Claude Code.

- [ ] **Set list can currently only be added to via MCP.** When the set list is opened, it should
      say so — tell the user that set lists are added through MCP for now, rather than leaving an
      apparently empty list with no explanation.

- [x] **Stem processing progress stays at 0%.** When processing stems, the progress indicator
      doesn't update — it shows nothing but 0% for the whole run. Report real progress through
      the stem separation/processing stage.

- [x] **Vocal separation deserves first-class docs.** We delineate (isolate) vocals and can stop
      vocal clashes between tracks — a headline capability. Make it a first-class citizen in the
      documentation: what it does, when to use it, and how to avoid two vocalists clashing.

- [ ] **Lock buttons for hot cues and memory cues.** Add a lock button to the top of the hot cue
      pads and a separate lock button for the memory cues; each locks its cues so they can't be
      deleted or edited while locked.

- [x] **Red deck-volume overlay during crossfade is distracting while scratching.** Moving the
      crossfader up/down also ramps the deck volume levels, and the red volume-level overlay on
      the waveforms is really distracting for scratching. Consider removing (or hiding) the volume
      level display while crossfading.

- [x] **Output device should revert when USB interface is replugged.** Unplugging the USB
      interface falls back to the onboard card ("Starship/Matisse"), which is sensible; but
      replugging the interface should restore the previously chosen output device rather than
      leaving the fallback selected. Remember and re-select the last device on reconnect.

- [ ] **Windows comeback.** The Windows code is parked on branch `park/windows`; start from there. Still unproven
      on real hardware: cue-on-master routing over WASAPI and the installer's end-to-end run.

- [ ] **Decide whether the library scan should include .mp4.** `TrackScanner.cs:10` omits
      it although the decoder handles it.

- [ ] **Third-party audit of the analysis code.** Read `src/Sholto.App.Analysis`, BeatTracking and
      StemWorker for ported algorithms/models (htdemucs, Beat This!) and check licences and notices.

- [ ] **CI follow-ups.** Cache the beat model by sha and key the NuGet cache on packages (cache at
      6.3/10 GB); smoke-run the published binary on rc tags; harden wall-clock-risk tests
      (`RankTracksScopeTests`, `RankTracksHandlerTests`, `MinimapControlTests`, `EffectResetTests`).
      Test parallelism plan: `~/.claude/plans/sholto-test-parallelism.md`.

- [ ] **Phrase markers can land 4 bars late (seen 2026-12-18).** F1 done (snap moves a boundary at
      most 2 bars; half-phrase lines for strong changes). Remaining F0 and F2-F6, with the verification
      plan, in `~/.claude/plans/sholto-phrasing-audit.md`.

- [ ] **DBus AppMenu logs a false "crash" on every start.**

## Waiting on you

## Parked

- [ ] **First-run tutorial.** Walk a new user through the library, decks, waveforms, search,
      crates and tags, ending with the Faceplate at full size as the controller chapter. Nothing
      else teaches keyboard shortcuts or on-screen moves (BPM click, double-click re-analyse,
      M for a marker) now the README how-tos are going. Backlog, not Faceplate work.

- [ ] **Ears for the Harness: record and measure what Sholto plays.** Eyes and hands exist:
      `tools/Sholto.Interface.MainUI.Harness` takes screenshots of the real window and its
      scenarios drive it through the real gesture stack (no screen); Bench's `state` subcommand
      gives a numeric state dump. What is missing is ears: record the PipeWire `.monitor` output
      during a Harness scenario and measure it (RMS per channel, silence, spectrum). Desktop only,
      CI has no sound card; in CI the same measurements run on Bench's offline render.

- [ ] **Audit class cohesion and propose a folder structure (run LAST, after the refactor).**
      `src/Sholto.App/` and `src/Sholto.App.Audio/` have area folders now; look at the other projects. Bench's
      purpose-named folders are the model. Group by cohesion, name for purpose, list what is
      already well-placed, flag any cross-project move as an onion question, and respect
      port/adapter boundaries (licensing arm's length). Deliverable is a proposal in
      `~/.claude/plans/sholto.md`, not a mass move.

- [ ] **Real-time audio performance: measure, then change GC settings.** Step 0 is DONE: the
      callback histogram is in (2026-12-19). Click the status dot (System report) after a set: the
      "Audio timing" card shows p50 / p99 / p99.9 / max callback time against the ~20 ms deadline,
      callbacks over it (must stay 0) and late wake-ups. It is read when the report opens; the
      `[AudioTiming]` log line says the same once a minute and at exit. Next, as 20-minute A/Bs on the
      same set (compare over-deadline, p99.9, max): `PublishReadyToRun=true`, then
      `GCSettings.LatencyMode = SustainedLowLatency`. Full analysis,
      including the "do not do" list (NoGCRegion, TieredCompilation off, TieredPGO off,
      PublishTrimmed, Native AOT): `~/.claude/plans/sholto.md`, "Analysis — .NET runtime &
      packaging for real-time audio".