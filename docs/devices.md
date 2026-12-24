# Supported devices

Sholto is made for the Pioneer DDJ-FLX4. Support for seventeen more from Pioneer, Hercules and
Numark is experimental and needs a version newer than v1.5.0. Any other controller, including a generic MIDI one or an MK2
version of one listed here, doesn't work.

| Device | Status&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | What to expect |
|---|---|---|
| **Pioneer DDJ-FLX4** | <img src="../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> | Plug it in and it works: jog wheels, pads, faders, knobs, lights, and its own sound card for speakers and headphones. The [controller guide](features.md#your-ddj-flx4) on screen explains every control. |
| **Pioneer DDJ-400** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Should do the same jobs as the DDJ-FLX4, with a few differences. The level meters stay dark and there is no on-screen guide. Read [what to expect](ddj-400.md) before you plug one in. |
| **Pioneer DDJ-FLX10** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks 1 and 2, mixer, loops, pads and the stem buttons. No headphone cue; the jog displays are not used. [What to expect](ddj-400.md) |
| **Pioneer DDJ-FLX6 and FLX6-GT** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks 1 and 2, mixer, loops and most pad pages. No headphone cue. The GT is assumed to be the same. [What to expect](ddj-400.md) |
| **Pioneer DDJ-1000** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks 1 and 2, mixer, loops and pads. No headphone cue; the jog displays are not used. [What to expect](ddj-400.md) |
| **Pioneer DDJ-1000SRT** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks 1 and 2, mixer, loops and pads. No headphone cue; the jog displays are not used. [What to expect](ddj-400.md) |
| **Pioneer DDJ-800** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks 1 and 2, mixer, loops and pads. No headphone cue; CUE/LOOP CALL does nothing. [What to expect](ddj-400.md) |
| **Pioneer DDJ-SX3** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks 1 and 2, mixer, loops and pads. No headphone cue. [What to expect](ddj-400.md) |
| **Pioneer DDJ-SR2** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks 1 and 2, mixer, loops and pads. No headphone cue. [What to expect](ddj-400.md) |
| **Pioneer DDJ-SB3** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks, mixer, loops and most pad pages. No headphone cue; the button lights may stay dark. [What to expect](ddj-400.md) |
| **Pioneer DDJ-200** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks, mixer and hot-cue pads only. No headphone cue; load tracks with the keyboard or mouse. [What to expect](ddj-400.md) |
| **Hercules DJControl Inpulse 300** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks, mixer, loops, browse and most pad modes. Headphone cue is set up on its own sound card, but untested. On deck 2, SHIFT with a button does nothing. Maker's list and Mixxx. [What to expect](ddj-400.md) |
| **Hercules DJControl Inpulse 200** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks, mixer, loops, browse and the four pad modes. Headphone cue is set up on its own sound card, but untested. On deck 2, SHIFT with a button does nothing. Maker's list and Mixxx. [What to expect](ddj-400.md) |
| **Hercules DJControl Inpulse 500** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks, mixer, loops, browse and most pad modes. Headphone cue is set up on its own sound card, but untested. The FX section does nothing. Numbers from Mixxx, checked in part against the maker's list. [What to expect](ddj-400.md) |
| **Hercules DJControl Starlight** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks, bass, filter and pads. Headphone cue is set up on its own sound card, but untested. Load tracks with the keyboard or mouse. Numbers from Mixxx alone. [What to expect](ddj-400.md) |
| **Numark Mixtrack Pro FX** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks, mixer, loops and browse. The pads are hot cues only. No headphone cue. Numbers from Mixxx alone. [What to expect](ddj-400.md) |
| **Numark Mixtrack Platinum FX** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks 1 and 2, mixer, loops and browse. The pads are hot cues only. Headphone cue is set up on its own sound card, but untested; the wheel displays are not used. Numbers from Mixxx alone. [What to expect](ddj-400.md) |
| **Numark Party Mix** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Decks, mixer and browse. The pads are hot cues only and the wheels only nudge. No headphone cue. Numbers from Mixxx alone. [What to expect](ddj-400.md) |

<!-- Adding a device: copy a row above and keep the chip that matches its status; an experimental device links its own
     page with a test checklist, like ddj-400.md. Add its name to its brand's row in README.md and in the table under id="devices" in site/index.html too. -->

## What the two words mean

- <img src="../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> We have used it with Sholto on a real unit and confirmed that it works.
- <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> Nobody has confirmed it on a real unit yet, so parts may not work.
  Try it at home before you play a set on it. We built it from the maker's published MIDI list (the list of signals each
  button and knob sends) or, where the table says so, from the numbers in the mapping of [Mixxx](https://mixxx.org).

The Pioneer units rest on the maker's lists. Thank you to the Mixxx developers and the people who mapped the Hercules and
Numark units there: for four of the seven, their work is the only source we found. We read their files to learn which number
belongs to which control, and wrote our own mapping from that.

## Do I need a controller?

To mix, yes. The channel faders, crossfader, EQ, filter, stem levels and pad effects are not on the screen yet. Without a
controller, the mouse and keyboard search, load, play, set cues and loop.

## Test an experimental one

If you own one, 15 minutes of your time is what moves it to "Supported".

1. Follow the [15-minute checklist](ddj-400.md#test-it-15-minutes); it covers all of them. Start with the volume low.
2. Note yes, no, or what happened instead, for each line. "It all worked" is just as useful as a fault.
3. [Open an issue](https://github.com/freedomfirst26/sholto/issues) called "Controller test: " and your model, with your notes, your Linux version
   and the log file the page tells you how to collect.

A device becomes "Supported" once its checklist passes on a real unit.

## Ask for another controller

[Open an issue](https://github.com/freedomfirst26/sholto/issues) called "Controller request", and say:

- the make and exact model,
- whether you could spend 15 minutes testing it,
- a link to the maker's MIDI list, if you know of one.

Asking doesn't guarantee support, but it helps us choose what comes next. A link to another DJ app's mapping helps too, but
please don't paste the file: its licence may not let us use it.

Pioneer and DDJ are trademarks of AlphaTheta Corporation, Hercules and DJControl of Guillemot Corporation, Numark and Mixtrack
of inMusic Brands. Sholto is not connected with any of them, nor with Mixxx.
