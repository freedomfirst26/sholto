# Supported devices

Sholto is made for the Pioneer DDJ-FLX4. DDJ-400 support is experimental. Any other controller, including a
generic MIDI one, doesn't work.

| Device | Status&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; | What to expect |
|---|---|---|
| **Pioneer DDJ-FLX4** | <img src="../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> | Plug it in and it works: jog wheels, pads, faders, knobs, lights, and its own sound card for speakers and headphones. The [controller guide](features.md#your-ddj-flx4) on screen explains every control. |
| **Pioneer DDJ-400** | <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> | Should do the same jobs as the DDJ-FLX4, with a few differences. The level meters stay dark and there is no on-screen guide. Needs a version newer than v1.5.0. Read [what to expect](ddj-400.md) before you plug one in. |

<!-- Adding a device: copy a row above and keep the chip that matches its status; an experimental device links its own
     page with a test checklist, like ddj-400.md. Copy it to the table under id="devices" in site/index.html too. -->

## What the two words mean

- <img src="../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> We have used it with Sholto on a real unit and confirmed that it works.
- <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> We built it from the maker's published MIDI list (the list of
  signals each button and knob sends). Nobody has confirmed it on a real unit yet, so parts may not work.
  Try it at home before you play a set on it.

## Do I need a controller?

To mix, yes. The channel faders, crossfader, EQ, filter, stem levels and pad effects are not on the screen yet. Without a
controller, the mouse and keyboard search, load, play, set cues and loop.

## Test an experimental one

If you own one, 15 minutes of your time is what moves it to "Supported".

1. Follow the checklist on its page: [DDJ-400](ddj-400.md#test-it-15-minutes). Start with the volume low.
2. Note yes, no, or what happened instead, for each line. "It all worked" is just as useful as a fault.
3. [Open an issue](https://github.com/freedomfirst26/sholto/issues) called "DDJ-400 test", with your notes, your Linux version
   and the log file the page tells you how to collect.

A device becomes "Supported" once its checklist passes on a real unit.

## Ask for another controller

[Open an issue](https://github.com/freedomfirst26/sholto/issues) called "Controller request", and say:

- the make and exact model,
- whether you could spend 15 minutes testing it,
- a link to the maker's MIDI list, if you know of one.

Asking doesn't guarantee support, but it helps us choose what comes next. Please don't paste another DJ app's mapping
file: its licence may not let us use it.
