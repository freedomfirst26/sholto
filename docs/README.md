# Sholto — the guide

Every part of the screen, what you click, and what you press on the DDJ-FLX4.

**Other pages:** [Install](install.md) · [Supported devices](devices.md) · [Features](features.md) · [Feature map](feature-map.md) · [Decks](deck.md) ·
[Library](library.md) · [Search](search.md) · [Themes](themes.md) · [Waveforms](waveforms.md) ·
[Bring your own AI](bring-your-own-ai.md) · [Licence](license.md) · [For developers](developers.md) · [Architecture](architecture/README.md)

![Sholto's main window: the library on top and two decks below, each with a section map and waveform](../pictures/sholto-hero.webp)

## What's on screen

1. **Top bar** — the **Settings** menu, the controller guide icon, the controller dot, and the **?** for the tour. → [below](#top-bar)
2. **Library column headers** — ANALYZED · TAGS · ARTIST · TRACK · BPM · KEY · TIME. → [library.md](library.md#the-columns)
3. **Track list** — every track in your music folder, one row each. → [library.md](library.md)
4. **Section map** — the whole song as coloured blocks: intro, build, drop, breakdown. → [deck.md](deck.md#section-map)
5. **Disc, BPM and stem chips** — the spinning platter, its progress ring, the BPM, and VOX / INST / DRMS. → [deck.md](deck.md#stems)
6. **Track title and key chip** — what's loaded, its Camelot key, the Key lock padlock and, if you tick Settings ▸ Show auto gain on the decks, the auto gain chip (how much the track is turned up or down to match the other deck; hover the title for it otherwise). → [deck.md](deck.md#key-chip-and-camelot)
7. **Waveform** — the scrolling track: frequency bands, beatgrid, vocals, loops, memory cues, saved loops and hot cues; the tab at its right edge slides out the list of hot cues and memory cues. → [deck.md](deck.md#waveform)
8. **Hot-cue tab** — the edge of the hot-cue list on each deck's right (once a track is loaded): eight colour slots and the number of cues set. Point at it to see the numbered flags, click it to slide out the list of eight: click an empty row to set a cue, click a set one's bar number to jump there or the rest of the row to name or colour it, and pick Play mode or Hold mode for each. The switch at the top of the list shows the memory cues and saved loops instead. → [features.md](features.md#reading-your-tracks)

Vocals are split out of every track, shown as the green vocal lane on the
waveform, and Sholto warns you when two decks' vocals would clash. →
[features.md](features.md#vocals-separation-and-clash-avoidance)

There are two decks. Deck 1 is the upper pair (4–8), Deck 2 the lower one.

## Top bar

- **Settings → Tour…** (**F1**) — the guided tour: an amber pointer shows each part of the screen and you try the moves. Start it, resume it or replay any chapter. See [features.md](features.md#the-tour).
- **Settings → Theme** — pick a colour theme; each entry shows its own colour swatches. See [themes.md](themes.md).
- **Settings → Layout Wizard…** — try every theme on the whole app, then choose the waveform style (3-BAND or RGB). See [themes.md](themes.md) and [waveforms.md](waveforms.md).
- **Settings → Folders…** — choose the folder Sholto scans for music (**Music folder**) and the folder it keeps the separated stems in (**Analysis folder**). See [library.md](library.md#folders).
- **Settings → Output device…** — choose which sound card or headphones Sholto plays to. Your choice is remembered.
- **Settings → Auto gain** — ticked, every track plays at the same loudness (loud masters turned down, quiet ones up, under TRIM); unticked, tracks play as mastered. On from the start, and remembered. See [deck.md](deck.md#auto-gain).
- **Controller icon** — opens the controller guide, a picture of your DDJ-FLX4 with every knob, pad and button explained. See [below](#your-controller).
- **Controller dot** — green means your DDJ-FLX4 is connected. It turns red and reads **Reconnect USB** when the controller drops off; Sholto keeps trying to reconnect on its own, so if it stays red, unplug and replug the USB cable. A controller whose support is [experimental](devices.md) is named beside the dot.
- **?** (far right) — opens the tour's menu, the same as **F1** or **Settings → Tour…**.

## Your controller

Every knob, pad and button on the DDJ-FLX4 — including the Shift combinations — is
documented in the controller guide: click the controller icon in the top bar for a
picture of your controller with each control explained. With it plugged in, press
anything and the guide lights up the matching control and tells you what it does.

Made for the DDJ-FLX4 <img src="../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported">. [Seventeen more from Pioneer, Hercules and Numark](ddj-400.md) <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> may work in part, and the controller guide
has no picture of it. What works with what: [Supported devices](devices.md).

Transport is controller-only: nothing on screen starts, stops, or jumps the music.

## Keyboard at a glance

| Key | What it does |
|---|---|
| *Search's keys* | Everything marked "(search open)" below, plus Enter, ↑ / ↓ and Backspace-to-remove-a-filter in search, is **off by default**: search is mouse-only apart from typing, Esc and Space. Turn them on with `GlanceOptions.KeyboardShortcutsEnabled` |
| **Space** | Open search — tracks ranked by fit against the deck you're not loading into. What you can type: [search.md](search.md) |
| **Shift + 1** / **Shift + 2** (search open) | Load the highlighted track straight onto Deck 1 / Deck 2 |
| **← / →** (search open) | Choose which deck **Enter** loads onto |
| **Tab** (search open) | Switch between the track list and the side list (crates, tags) |
| **Ctrl + L** (search open) | Add the highlighted song, crate or tag to the Track List; search stays open |
| **Alt + 0** to **Alt + 5** | Rate the highlighted song 0 to 5 stars (Track List or search; 0 clears) |
| **Ctrl + Z** | Undo the last load within 10 s: the previous track returns, paused where you left it |
| **↑ / ↓** | Move up and down the track list |
| **1** / **2** | Load the highlighted track onto Deck 1 / Deck 2 |
| **Enter** | Open the actions menu for the highlighted track |
| **P** / **Shift + P** | Play or pause Deck 1 / Deck 2 |
| **T** / **Shift + T** | Start Deck 1 / Deck 2 on the playing deck's next phrase, in time, with IN and OUT markers for your mix; press again to cancel. See [Phrase-queued start](features.md) |
| **M** / **Shift + M** | MEMORY on Deck 1 / Deck 2: save the running loop as a saved loop, otherwise a memory cue at the playhead |
| **I** / **Shift + I** | LOOP IN on Deck 1 / Deck 2: mark where a loop starts (with a loop running, move its start here) |
| **O** / **Shift + O** | LOOP OUT on Deck 1 / Deck 2: end the loop here and start looping (with a loop running, move its end here) |
| **L** / **Shift + L** | RELOOP on Deck 1 / Deck 2: bring back the last loop, or jump to the start of the running one |
| **[** / **]** | CUE/LOOP CALL ◀ / ▶ on Deck 1 (hold **Shift** for Deck 2): halve / double a running loop, otherwise jump to the previous / next memory cue or saved loop |
| **Backspace** / **Shift + Backspace** | DELETE on Deck 1 / Deck 2: delete the running saved loop, else the point you last jumped to, else the one under the playhead |
| **K** / **Shift + K** | Turn Key lock on or off for Deck 1 / Deck 2: with it on, the tempo changes the speed but not the key |
| **C** / **Shift + C** | Turn headphone cue on or off for Deck 1 / Deck 2, like the controller's headphone buttons |
| **,** / **.** | Halve / double the length of the pad effect you are holding or held last, like BEAT ◀ / ▶ |
| **G** | Open the tempo and beatgrid tuner on the deck you're working on |
| **↑ / ↓** (tuner open) | BPM ±0.1 — hold **Shift** for ±1 |
| **← / →** (tuner open) | Slide the grid ±10 ms — hold **Shift** for ±1 beat |
| **Esc** | Close the tuner |
| **F11** | Toggle fullscreen |
| **F1** | The tour: open its menu, or pause it |

## Themes

Sholto ships with eleven colour themes, picked from **Settings → Theme** or tried on
in the **Layout Wizard**. A theme
recolours the whole app — the library, the section map, and the waveform's bands,
grid, playhead, markers and loop. You can write your own and drop it in a folder;
see [themes.md](themes.md).
