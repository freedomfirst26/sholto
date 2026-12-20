# Phrase transitions: the next track comes in on the next phrase

Branch `docs/phrase-transitions-plan`. Planning only: nothing under `src/`, `tests/` or `tools/` changes on this branch.
The implementation plan is [plan.md](plan.md); this page is the spec it argues from.

Read for this (2026-12-19): the Opus investigation of `develop` @ 0710233c (no file under `src/`, `tools/` or `tests/`
changed between that commit and 18f35ab5), the djay Pro 6 market research, the approved design (below), the docs plan,
and the maintainer's decisions of 2026-12-19, which override the older notes (the five-recipe menu, Bass swap as the default,
and the FLX4 TRANSITION pad page are void). The source notes live outside the repo
(`~/.claude/plans/sholto-phrase-transitions/`); everything a builder needs from them is copied here.

![The approved design: queued with the pencil, the editor, and the 8 bars → 1 bar → mixing frames](design-v3.webp)

---

## 1. What the DJ gets

Press **SHIFT + PLAY** on the paused deck (or **T** for Deck 1, **Shift + T** for Deck 2). A countdown in bars appears on
both waveforms and as a chip between the decks: 8 … 1, then the beats of the last bar, then the mixing icon. The
incoming deck starts silently two bars early, tempo- and bar-locked to the playing deck, and comes in exactly on the
playing deck's next phrase line. From phase 2 it blends in (a stepped crossfade, its bass held back) and the outgoing
deck stops at the end. The pencil on the chip opens an editor: **Blend** or **Cut** on the left; on the right an **OUT**
and an **IN** column, each with VOX / INST / DRMS on-off and LOW / MID / HIGH levels. Press SHIFT + PLAY (or T) again
to cancel.

## 2. Decisions

"the maintainer" rows are his 2026-12-19 decisions. "Plan" rows are defaults this plan takes; each can be redirected without
touching the rest.

| # | Decision | Source |
|---|---|---|
| 1 | One recipe: Blend by default; any transition can be switched to Cut | the maintainer |
| 2 | Blend is a stepped crossfade ("90/10 → 80/20 …"), one step per bar | the maintainer |
| 3 | Blend lasts 8 bars; during bar k the position is (k+1)/9 (11 %, 22 % … 89 %), through the crossfader's own curve | Plan |
| 4 | Cut swaps on the line: outgoing silent and paused, incoming in; OUT/IN settings do not apply | Plan |
| 5 | A pencil on the transition opens a ModalShell editor: Blend/Cut left, OUT and IN right | the maintainer |
| 6 | Each column: three stem on/off toggles and LOW/MID/HIGH levels | the maintainer |
| 7 | Levels are caps (0..1, 1 = untouched) multiplied into the DJ's own knob | Plan |
| 8 | Defaults: all stems on, OUT EQ full, IN LOW at 0, IN MID/HIGH full; nothing else automatic | the maintainer |
| 9 | IN LOW returns on the window's last phrase line, its end, unless the DJ touched LOW first | the maintainer; "last line = end line" is the plan's reading |
| 10 | SHIFT + PLAY on the incoming deck queues it to the next phrase; again cancels | the maintainer |
| 11 | Keyboard: T queues Deck 1, Shift + T Deck 2 (the existing Shift = Deck 2 rule); again cancels | the maintainer (T), repo rule (Shift) |
| 12 | Countdown in bars on both waveforms plus a chip in the sync strip | the maintainer |
| 13 | The outgoing deck pauses at the end and stays loaded; the incoming keeps the outgoing tempo | the maintainer |
| 14 | The DJ's faders are the ceiling: automation only takes sound away | the maintainer |
| 15 | Hand wins: a touched EQ band or stem is released at once; channel fader and crossfader release the gain lanes only after the line | Plan |
| 16 | If the DJ took back the outgoing gain (fader or crossfader), the outgoing deck is not paused at the end | Plan |
| 17 | The conductor checks the bar number, not only the beat phase | the maintainer |
| 18 | Exit: the outgoing deck's next phrase line at least 4 beats ahead | Investigation |
| 19 | Entry: the incoming playhead snapped back to its phrase line; a cue up to 1 beat before a line snaps forward to it | Investigation |
| 20 | Ride-along: while queued, the incoming waveform scrolls with the outgoing one (picture only) | Design |
| 21 | The editor can be changed until the line and is locked while mixing | Plan |
| 22 | Phase 1 ships the queued start alone: the incoming deck comes in on the line at the DJ's own fader | Plan |
| 23 | Linux only; Windows is paused | the maintainer |

**Out of scope:** planning ahead by Shift-clicking the minimaps, saved transitions, entry suggestions
(`ComplementaryRanker`), Automix and chained queues, the TRANSITION pad page, SMART FADER, Esc to cancel, editing the
length, loops during a transition (a loop cancels it), removing the dormant `MarkerLink` model, Windows.

## 3. How it works

- **Bus** (`Sholto.Data/Transitions/`): commands `QueueTransition` and (phase 2) `ChangeTransitionSettings`; state
  events `TransitionChanged` (stage, decks, bars, countdown, blink) and (phase 2) `TransitionSettingsChanged`.
- **App** (`Sholto.App/Transitions/`): `TransitionConductor`, a frame-tick handler at order 5 (after the performance tick
  at 0, before the vocal-clash monitor at 11), owns the timing: Armed → PreRoll → the line → Running → Done, or
  Cancelled / Refused. Plans are in bars (`TransitionPlan(FromDeck, ToDeck, FromBar, ToBar)`), so a grid nudge or a
  BPM edit moves them. An `ITransitionAutomation` owns the sound: `GateAutomation` in phase 1 (silent pre-roll, open on
  the line), `BlendCutAutomation` from phase 2.
- **Audio**: automation is multiplicative and never writes the DJ's own values: a gain stage on `DeckGain`, an EQ cap
  per band in `DeckMixer`, a cap per stem group in `StemControl`. Phase 3 lands the steps on the exact sample in
  `CueOutputRouter`.
- **Screen** (`Sholto.Interface.MainUI/PhraseTransitions/`): the chip in the sync strip, the windows and countdown on both
  waveforms, boxes on both minimaps, the ride-along, and the editor. The MainUI folder is `PhraseTransitions`, not
  `Transitions`: inside `Sholto.Interface.MainUI.*` a `Transitions` namespace would shadow Avalonia's `Transitions` type.
- **Controller and keyboard**: SHIFT + PLAY arrives as its own note (0x0E, captured on the maintainer's unit in D0; PLAY is 0x0B and Shift + CUE is
  CUE + 0x3C), mapped to gesture `play.queue`; PLAY on the incoming deck blinks from `TransitionChanged.FlashOn`. The
  keyboard's T shares the gesture id. Both go through the Inspect gate.

## 4. Phases

| Phase | Ships | Proof |
|---|---|---|
| 1 Phrase-queued start | SHIFT+PLAY / T; silent pre-roll; lock and whole-bar check; in on the line; chip, windows, minimap boxes, ride-along, PLAY blink | Conductor tests; harness state on the line: bar equal, phase ≤ 5 ms; the maintainer's ears |
| 2 Blend / Cut and the editor | Stepped blend, cut, stems and EQ caps, IN LOW off, hand wins, outgoing pauses; pencil editor; lanes on the waveforms | Automation tests; harness proof; the maintainer's ears |
| 3 Sample-accurate steps | Every gain step lands on its sample on the audio thread | Router test; bench WAV onset within 1 ms of the line |
| Docs (final) | README section, deck.md, features, cheat sheets, site, CHANGELOG, pictures | Pictures looked at; `site/check.py` |

## 5. Waves

| Wave | Tasks | Parallel |
|---|---|---|
| 0 | 1-2 | 2 |
| 1 | 3-8 | 6 |
| 2 | 9-10 | 2 |
| 3 | 11 | 1 |
| 4 | 12 | 1 |
| 5 | 13-17 | 5 |
| 6 | 18-19 | 2 |
| 7 | 20 | 1 |
| 8 | 21-22 | 2 |
| 9 | 23 | 1 |
| 10 | 24 | 1 |
| 11 | 25-26 | 2 |

26 tasks, at most 6 builders at once. Waves 0-3 are phase 1, 4-7 phase 2, 8-9 phase 3, 10-11 the docs.

## 6. Checks on the maintainer's decks

| # | When | Check | Pass |
|---|---|---|---|
| D0 | Any time before D1 | Capture the SHIFT + PLAY note | **Pass after fix (2026-12-20):** 0x0E on 0x90 / 0x91, `ShiftPlayNote` updated |
| D1 | After wave 3 | Queue on 3 real pairs; early press; cancel; blink | In on the line, right bar, no audible jump |
| D2 | After wave 7 | Blend and Cut by ear; IN LOW at the end; touch LOW; raise the fader early | Smooth steps, no clicks, hand wins |
| D3 | After wave 9 | Cuts and first downbeats by ear; record a mix | Tight; recording sounds right |
| D4 | During wave 10 | Run SiteCaptures for the site clip (real library) | `site/assets/transition.*` committed |
| D5 | Release | The normal RC test | As usual |

## 7. Findings

- **The headless Bench cannot analyse.** `analyse` is a MainUI-harness step only (`ScenarioRunner.cs:95` hands it to
  the ui host), so phases 1-2 prove alignment through the harness state, and task 22 adds a made-up grid to the Bench
  for the phase-3 audio proof.
- **Frame-clock steps are late by up to one frame plus one period** (about 17 + 20 ms). That is masked when the incoming
  deck opens at 17 % gain (the first blend step, sin(π/18)), but audible on a Cut, where the outgoing downbeat is
  clipped late. Phase 3 fixes it.
- **The magnet can move the outgoing deck.** If its lock breaks, its centre-zone snap may pick either deck
  (`MagnetSnap.Quantize` prefers the last-jogged one). The conductor re-syncs the incoming deck on the same frame, so
  the magnet never sits unlocked long enough (120 ms dwell) to choose. Pinned in task 9.
- **Tempo reach is not readable before trying.** `IDeckTempoControl` has no range getter, so queueing tempo-matches the
  incoming deck first (what BEAT SYNC on a paused deck does today) and refuses when it could not reach.
- **Editor stem toggles never touch the deck's own stem state.** With caps, the deck's VOX / INST / DRMS chips and pads
  keep showing the DJ's own choice during a transition.
- **`Sholto.Data` is a flat folder of 238 files.** New messages go in `Sholto.Data/Transitions/` per the folder rule;
  sorting the rest is a separate task.
- **SHIFT + PLAY is note 0x0E, not 0x47 (D0, 2026-12-20).** Captured with aseqdump on the maintainer's DDJ-FLX4: holding SHIFT
  sends note 0x3F on channels 0/1; SHIFT + PLAY sends Note On 0x0E, velocity 127, on 0x90 (deck 1) and 0x91 (deck 2).
  0x47 (Mixxx's value, which the plan had guessed) is never sent for the chord; it is the deck-2 LOAD note on
  channel 7. `DdjFlx4Options.ShiftPlayNote` is now 0x0E.
- **Each builder writing `CHANGELOG.md` would collide inside a wave**, so only the phase-closing tasks and the docs wave
  write it and the user docs.
- **The repo's CLAUDE.md disagrees with itself on merging:** "Where work runs" says cloud sessions never merge into
  `develop`; "Before your final push" step 4 says merge into `develop`. This plan follows step 4 (the brief's choice).

## 8. Open questions (the default is used unless the maintainer says otherwise)

| # | Question | Default |
|---|---|---|
| 1 | Is "the last phrase line" the window's end? | Yes, the end line |
| 2 | Blend length | 8 bars |
| 3 | Step levels | 11 % steps through the crossfader curve |
| 4 | A cancel button on screen? | No; press again |
| 5 | Keep a phase-1 "start only" mode after phase 2? | No; Blend replaces it |
