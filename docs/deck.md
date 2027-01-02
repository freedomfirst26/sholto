# The decks

The bottom half: two decks, each with a section map, a waveform, a spinning
disc, and its BPM and key. Everything that moves the music is on the
controller — the screen shows you what's happening. For what each control
does, click the controller icon in the top bar.

## Stems

Sholto splits every track into four parts and groups them into three you can
play with: **vocals**, **instrumental** (bass and everything else), and
**drums**. Drop the vocal out, bring the beat back, all live. What the
separated vocals are for — the vocal lane and clash warnings — is in
[Vocal separation](features.md#vocals-separation-and-clash-avoidance).

**On screen:** the three chips under the disc — **VOX** (green), **INST**
(red), **DRMS** (blue), in that order. Filled in means you can hear that part; hollow with
coloured text means it's muted. The chips appear only once the stems are ready,
and they show state — they aren't buttons.

While the stems are being made, a small chip stands there instead and counts up: **Processing stems 40%**.

![Deck 1 while its stems are being made: under the disc, a small chip reads "Processing stems 40%"](../pictures/stems-processing.webp)

Mute stems with pads 1–3 on the SAMPLER page, or solo one with pads 5–7 (press the soloed pad again to bring all three back); ride their levels by holding a deck's **SHIFT** and turning **HI / MID / LOW** (vocals / instrumental / drums). Knob centre is full level; turning left fades the stem to silence. The controller guide in the top bar shows both.

The glow in the middle of the disc is the track's three bands (bass, mid, high) at the playhead. A stem that's down — muted, or turned all the way down — greys the band its knob rides: SHIFT + LOW (drums) the bass glow, SHIFT + MID (instrumental) the mid, SHIFT + HI (vocals) the high. It's back in colour as soon as the stem comes back up. Hover the disc to read which stem is down.

![Deck 1's disc twice: on the left every stem up and the bass glow purple; on the right the drums turned down with SHIFT + LOW, the bass glow grey and the DRMS chip dimmed](../pictures/stem-band-down.webp)

Stems are built in. The first time, Sholto downloads Meta's htdemucs weights (84 MB). The first
analysis of a track takes a few seconds on an NVIDIA graphics card (with the optional GPU pack)
or from half a minute to a few minutes on the processor; after that it's instant. The four files are
cached under `~/.local/share/sholto/stems/` and are uncompressed — budget around
175 MB a track. Beat loops need them too, so a very fresh track won't loop for
the first few seconds.

With all the stems up you hear the original track, exactly. Mute the drums and they are gone: before it
uses the stems, Sholto checks that they match the track in level and timing. If they don't, the deck
plays the separated parts on their own, which can sound a touch duller with everything up but still
mutes cleanly, and the log says why.

Tracks split by an older version are split again the first time you load them, because their drums
could be too quiet to remove. Until that is done the deck plays the original and the stems show as not
ready. The old files are only replaced once the new ones are complete, and they still play if the
track can't be split again (no stem worker, or it failed).

## Vocal clash

![Both decks playing, their vocals about to overlap: the stretch hatched in red on both waveforms, and the red "VOCAL CLASH IN 2 BARS" badge in the strip between the decks](../pictures/vocal-clash.webp)

Two vocals singing over each other is the classic train wreck. Sholto sees it
coming and tells you before it happens.

**What you see:**

- **Red hatching on both waveforms.** The stretch where the two vocals will
  overlap is hatched in red, with red bars along its top and bottom, on both
  decks at once.
- **A badge between the decks** counts the bars down to it, for example
  "VOCAL CLASH IN 8 BARS". It is amber while the clash is far off and turns red
  and pulses in the last 4 bars. In the last bar it counts beats.
- **While it happens**, the badge reads "VOCALS CLASHING" with how many bars are
  left, and a red frame pulses round the waveforms.
- **A grey "NO VOCAL MAP" chip** in the same place means one deck's stems aren't
  ready yet, so Sholto can't tell where its vocals are. Hover it to see which deck.

![The badge three ways: amber "VOCAL CLASH IN 8 BARS", red "VOCALS CLASHING · 13 BARS", and the grey "NO VOCAL MAP" chip](../pictures/vocal-clash-badges.webp)

**When it counts.** Only when both decks are playing and you can hear both
singing. A deck counts as silent if:

- its vocals are off (pad 1 on the SAMPLER page),
- its vocals are turned right down (hold **SHIFT** and turn **HI** all the way left), or
- its channel fader (or the crossfader) is down.

Then there is no clash. The warning and the hatching clear at once, and they
come back if the vocals come back up while they still overlap. Sholto looks up
to 32 bars ahead (never more than 90 seconds).

**What to do about it:**

- Drop one deck's vocal: press its vocals pad on the SAMPLER page, or hold
  **SHIFT** and turn **HI** down.
- Or move the mix: bring the next track in later, cut the outgoing one sooner,
  or jump past the vocal.

**What it needs.** The stem analysis must have finished on both tracks: that is
where the vocal map comes from. The thin green bars in each waveform show it.

## Play, pause and the brake

**Keyboard:** **P** for Deck 1, **Shift + P** for Deck 2.

Pausing doesn't cut the sound dead — the deck spins down like a turntable whose
motor was switched off, about half a second, then stops. Press again while it's
still slowing and it changes its mind and comes back up to speed. Press it with a
hand on a stopped record and the deck plays when you lift the hand.

**While a track loads,** PLAY on a stopped deck is kept for the new track: the PLAY
button and the disc's ring blink, the deck says "plays when loaded", and the track
starts as soon as it lands. Press PLAY again to cancel; loading something else, undoing
the load, or a track that can't be loaded cancels it too. If the old track is still
playing, PLAY just stops it.

**Not ready yet.** Volume, EQ, filter, tempo and pad effects always work, and so do
stem mutes and levels once a track is on its way. Whatever needs the track itself (cues,
jumps, loops, sync, grid edits) does nothing on an empty or loading deck, and a short
message says why. If a track can't be loaded, the deck goes back to the one it had.

While a loop is running the jog wheel still lines it up: turning the side ring
(or SHIFT + the platter) shifts the deck a little earlier or later in the loop,
and the loop keeps its start and end, so a nudge never drags the playhead out
of it. A scratch overrides the loop while your hand is on the platter, and
the deck drops back into the loop, on the same beat, when you let go.

The jog wheels, CUE buttons, and headphone/master blend are all on the
controller — see the controller guide (top bar) for what each one does.

## Loops

A loop of four bars — one phrase — snaps to the beat you're on, started and
exited from the controller (see the controller guide). **On screen:** the loop
shows on the waveform as a translucent band with bright edges at the loop in
and out points, with a handle on each edge you can drag to resize it.

**Manual loops.** **LOOP IN** (key **I**) marks where a loop starts: the IN button
blinks and a dashed line with an arrow shows on the waveform. **LOOP OUT** (key
**O**) ends it there and starts looping. Both snap to the nearest beat; if OUT
lands at or before IN, the loop is one beat long, and if OUT snaps just behind
the playhead the deck jumps back one loop length so it still loops at once. OUT
with nothing marked does nothing. While a loop runs, IN or OUT moves that end to
where you are (never shorter than 10 ms). **SHIFT + IN** / **SHIFT + OUT** (IN
ADJUST / OUT ADJUST) hand that end to the jog wheel: each tick moves it 2 ms, never
snapped, touching the wheel does not scratch, and the end's button blinks; the same
chord again, the other end's chord, or the loop ending stops it. **RELOOP**
(**SHIFT + 4 BEAT/EXIT**, key **L**) brings back the last loop you used on this
track and jumps to its start, or with a loop running jumps to its start.
**Shift** on the keyboard means Deck 2, as everywhere.

Loops need the track's stems, so without the stem worker none of them start. Until
the stems are ready a loop button shows a short message instead.

## Tempo

The tempo fader speeds the deck up or down — see the controller guide for the
fader and its range switch. **On screen:** while the fader is off centre, two
small chips pop out above and below the BPM in the disc — the original tempo on
top, the current range underneath.

At the centre click the deck plays the file itself, sample for sample. Off
centre (and while you scratch or backspin) Sholto reads the track through a
high-quality resampler, so the top end stays as bright as at the track's own
speed and nothing folds back down as harsh whistles on a fast spin.

## Key lock

With Key lock on, moving the tempo fader (or BEAT SYNC, or Magnalock)
changes how fast the track plays but not its key: a vocal
sped up 8 % still sounds like the singer, and the key chip stays true for
harmonic mixing. It is on for both decks from the start and Sholto remembers it
for each deck. Turn it off and the deck behaves like a record player again,
faster and higher together.

**On screen:** the padlock beside the key chip, closed and coloured while Key
lock is on, open and grey while it is off; click it to switch. **Keyboard:**
**K** for Deck 1, **Shift + K** for Deck 2. **DDJ-FLX4:** hold **SHIFT** and press
**SAMPLER** for the KEY SHIFT page, then pad 1; the pad is lit while Key lock is on.

Scratches, backspins and the brake always sound like vinyl, and so does a
tempo below half or above double speed (the WIDE range). At the track's own
speed the sound is exactly the same with Key lock on or off.

![The key chip with the Key lock padlock: open on Deck 1 (off), closed on Deck 2 (on)](../pictures/key-lock.webp)

## Beatgrid

Sholto's beat detection is good but not perfect. Two things fix it.

**Correcting a doubled or halved tempo** — click the BPM in the middle of the
disc to open the tuner, then press **½**. That's the one-tap fix for a slow
track read at twice its speed: 128 becomes 64. Only the number changes. The
music plays at the same speed as before, and the beat lines, loops and beat jumps
stay where they were. From there the tempo fader moves the number and the music
together. The correction sticks to that track.

BEAT SYNC goes by the corrected number. If only one of the two decks has a
correction, it matches the tempo but not the beats, and Magnalock and the
phrase-queued start leave that pair alone.

**Sliding the grid onto the kicks** — from the tuner, or from the keyboard:

| Control | What it does |
|---|---|
| **G** | Open the tuner on the deck you're working on |
| **↑ / ↓** | BPM ±0.1 (**Shift** for ±1) |
| **← / →** | Slide the grid ±10 ms (**Shift** for ±1 beat) |
| **⟲** in the tuner | Back to what the analysis found |
| **×** or **Esc** | Close |

The controller has its own coarse nudge for the quick fix when the downbeat
landed on the wrong beat of the bar — hold **Shift** and press **BEAT ◀ / ▶**; see the controller guide. If a loop is
running it moves with the grid, so you can tap until the loop sits right by
ear.

Once you've nudged a grid, the loop band on that deck's waveform turns **red**
— a reminder that this loop is on your grid, not the detected one.

Fix the spacing with **↑ / ↓** first, then line it up with **← / →**.

## EQ, filter and faders

These all live on the controller — see the controller guide (top bar) for what
each knob and fader does.

**On screen:** the waveform draws a thin horizontal line at the channel fader's
height, so you can see the level without looking down. And when a deck ends up
completely silent — fader down, or the crossfader all the way to the other side
— the whole deck panel washes red.

## Auto gain

Some tracks are mastered loud and some quiet: without help you ride TRIM on every
new track so the drop doesn't jump out (or vanish). Auto gain does that for you.
While Sholto analyses a track it measures how loud it really is over the whole
song (its integrated loudness, in LUFS, the way radio and streaming services
measure it, ignoring silence and quiet breaks), and each deck is turned up or
down so every track plays at the same level.

- **It levels to -10 LUFS.** That is about how loud dance music is mastered
  today, so a typical club track moves only a few dB and the decks sound about as
  loud as before; older or quieter tracks come up to meet them. A track is turned
  up by at most 9 dB and down by at most 12 dB.
- **TRIM still works.** Auto gain sits under the TRIM knob: with TRIM in the
  middle the track plays at the levelled loudness, and turning TRIM moves it from
  there, just as before.
- **It is on from the start** and Sholto remembers your choice. Switch it off or
  on with **Settings ▸ Auto gain**: both decks change at once, and with it off
  every track plays at its mastered level.
- **Tracks analysed before this version** are measured the next time you load
  them, in a fraction of a second, without analysing the beats again.
- Until the loudness of a new track is known (a track being analysed for the
  first time takes a few seconds), the deck plays it as mastered. If it is already
  playing by then, it eases to its level over a few seconds instead of jumping.

**On screen:** the chip is hidden by default, to keep the decks calm. Hover a
deck's track title for the gain, for example **Auto gain +4.0 dB**. To see it
all the time, tick **Settings ▸ Show auto gain on the decks**: a small chip
appears beside the key and Key lock padlock, with a level icon and the gain in
dB, for example **−3.5 dB** for a loud master turned down or **+4.0 dB** for a
quiet one turned up; hover the chip for the track's measured loudness. Auto gain
works the same either way. The chip is also hidden while auto gain is off or the
loudness isn't known yet.

## Echo

A half-beat echo locked to the track's tempo, triggered from the controller —
see the controller guide. Switching it off stops feeding it but lets the tail
ring out — the classic echo-out, rather than a dead cut.

## Trans

A beat gate on the controller's PAD FX1 page: hold pad 4 and the deck is cut on
and off in time with the beat grid — the sound plays for the first half of each
chop and is cut for the second half — so the chops land on the beat however late
you press. Chops are a quarter of a beat long to start; the controller's **BEAT ◀ / ▶** buttons halve or double that, from 1/16 of a beat to 1 beat. Let go and the track
plays on, unbroken. Each cut fades in a few thousandths of a second, so there are
no clicks.

## Pad effects

Hold a pad on the controller's PAD FX1 page for an effect on that deck, and let go to
end it: pad 1 Echo, pad 2 Crush, pad 3 Roll, pad 4 Trans, pad 5 Reverb, pad 6 Flanger,
pad 7 Filter. All but Crush are locked to the track's tempo and have a length in beats,
which means something a little different for each:

| Effect | What you hear | What the length sets | Range (starts at) |
|---|---|---|---|
| **Echo** | Repeats of the music, fading away | The time between repeats | 1/8 to 4 beats (1/2) |
| **Roll** | A short slice played over and over | How long the slice is | 1/16 to 4 beats (1/4) |
| **Trans** | The track chopped on and off | How long one chop is | 1/16 to 1 beat (1/4) |
| **Reverb** | A big room around the music | How long the reverb takes to die away | 1 to 16 beats (4) |
| **Flanger** | The classic jet-plane whoosh | How long one whoosh up and down takes | 1 to 32 beats (16) |
| **Filter** | The highs swept away and back again | How long one sweep down and up takes | 1 to 32 beats (8) |

- **BEAT ◀ ▶** halve and double the length of the pad effect you are holding, or held
  last, on the deck you held it on. The **,** and **.** keys do the same. The deck shows
  the effect and its length beside the effect icons, like "Reverb 4 beats".
- Let go and the echo and reverb ring out; the flanger and filter ease back to normal.

The rest of the controller's BEAT FX section (FX SELECT, LEVEL/DEPTH, CH SELECT and
FX ON/OFF) does nothing in Sholto.

## Memory cues and saved loops

A track keeps as many **memory cues** (one spot) and **saved loops** (a start and
an end) as you like, in one list sorted by position, saved with the track. Each has
one of eight colours (memory cues start red, saved loops orange) and an optional
name.

- **MEMORY** (**SHIFT + CUE/LOOP CALL ▶**, key **M**, **Shift + M** for Deck 2): with
  a loop running, save it as a saved loop (once: the same loop is not saved twice);
  otherwise save a memory cue at the playhead, snapped to the beat (not when one is
  already there). A short confirmation appears at the bottom of the window.
- **CUE/LOOP CALL ◀ / ▶** (keys **[** / **]**): with a loop running, halve or double
  it (halving stops at 1/32 of a beat, and the loop keeps running); otherwise jump to the previous or next memory cue or saved loop (it does not
  wrap round). A memory cue only moves the playhead: playing stays playing, paused
  stays paused, so CUE then sets the cue point there. A saved loop jumps to its start
  and switches on.
- **DELETE** (**SHIFT + CUE/LOOP CALL ◀**, **Backspace**): deletes the saved loop
  that is running, else the point you last jumped to, else one right at the playhead;
  otherwise nothing.
- **Active loop:** star one saved loop per track and it switches on by itself when
  the track plays forward into it with no loop running (not while a
  phrase-queued start is under way).

**In the slide-out.** The list at the right of the waveform has a switch at the top:
hot cues on one half, memory cues and saved loops on the other, each with its count.
Both halves work the same way: click a row's bar number to jump there (the list stays
open, and a stopped deck stays stopped), click anywhere else on the row to rename or
recolour it, and point at it for the × that deletes it.

Each memory row has a flag or a loop icon in its colour, the bar and beat, the name,
the loop's length in beats and a star for the active loop. The running loop's row is
outlined. Each hot-cue row has its pad number in the cue's colour, the bar and beat,
the name and a round button that picks **Play mode** (the pad jumps to the cue and the
deck plays on) or **Hold mode** (the deck plays only while you hold the pad).
A name can be up to 64 characters. Esc or a click outside closes
the editor first, then the list. The list opens by itself on this side when the track
you load has memory cues or saved loops but no hot cues.

**On the waveform and the overview** you can click a flag or a saved loop's bar to
jump there, drag it to move it (snapped to the beat), drag a running loop's handles
to resize it, and right-click a flag for **Rename** (opens the slide-out at that row), **Colour**, **Active loop** and
**Delete**.

**Fixing the grid moves them too.** Nudging the beatgrid or changing its BPM moves
every memory cue, saved loop end, hot cue and the cue point with the beat it sits
nearest, so a 10 ms nudge moves them 10 ms, a whole-beat nudge leaves them on the
same sound, and a BPM change keeps each on its beat. Loading or re-analysing a
track never moves them.

Markers dropped with **M** in older versions show as red memory cues.

![Deck 1 with three memory cues (one named "Vocal in"), two saved loops (the starred one active), three hot cues and a running loop, with the slide-out on the right showing its memory side: five rows, each with its bar number, name and loop length](../pictures/memory-cues.webp)

## Magnalock

The chain in the strip between the decks is Magnalock's switch. It is on to start with; [click the chain to turn it off](#turning-magnalock-off).

When both decks are playing, both analysed, and their tempos are within 4%, the chain brightens: the
Magnalock is available (the chain is drawn open). Until then the open chain is faint. Nudge a deck with the jog wheel and, as the beats come
close, both waveforms glow green on the beat and the wheel gently holds. Let go
and the deck that started playing later locks to the grid of the one that was already playing, tempo included: the deck the crowd hears never changes tempo by itself, whichever wheel you nudged or deck you cued. Only BEAT SYNC, pressed on a deck, retunes that deck. Nothing to arm — while Magnalock is on it
just happens. It also snaps by itself when the phase meter's centre dot stays on the downbeat for a moment, and once locked it holds: the decks stay together until you grab a jog wheel, move a tempo fader, pause or beat-jump one deck. It does not snap while either deck is looping. A lock made before a loop stays on through it: the looping deck keeps the other's tempo, and a nudge with the jog wheel inside the loop stays where you put it. When the loop ends, the lock keeps the decks that far apart instead of pulling them back. While you're turning the wheel the glow becomes a full-height
green line on both decks, so you can see the two line up.

Once it has snapped (or you press **BEAT SYNC**), the chain closes on a green disc: the
decks are locked. Touching the jog wheel or the tempo fader, or the beats drifting
more than a few milliseconds apart, opens it again.

### Turning Magnalock off

Click the chain to turn Magnalock off, and click it again to turn it on. Off, the chain is grey with a slash through it, and nothing
happens by itself: no snap when you let go of the jog wheel or when the beats drift together, no hold on the wheel, no green glow.
The platter moves the deck freely and it stays where you put it. If the decks are locked when you click, they are let go at once, and
neither deck moves or changes tempo.

**BEAT SYNC** still works: a press matches tempo and beats and holds them until you touch the jog wheel or the tempo fader. After that
nothing locks again until you press it again. The chain stays slashed during that hold; the phase meter's green circle shows it.

Turning Magnalock back on never snaps the decks there and then: it waits for you to move a jog wheel. Sholto remembers the switch the
next time you start it.

![The strip between the decks, twice: Magnalock on with the open chain, and off with the chain grey and slashed](../pictures/magnalock-switch.webp)

**Known limitation.** Sholto's beat grids assume a constant tempo: each track gets one BPM, fitted as a straight line through its beats. Sync (Magnalock and BEAT SYNC) matches tempo and beat phase once. Once locked, the decks stay together until you take one back, but the grid itself is one tempo, so electronic tracks produced to a fixed grid stay locked. Tracks with a live drummer (disco, funk, rock) wander in tempo and will drift, and need nudging by hand. Rekordbox handles these with a "dynamic" beat grid; Sholto has no equivalent yet.

## Phase meter

The strip between the two decks shows how well they line up. In the middle a marker shows how far apart the two decks' beats are: a green circle on
the centre tick means in time, a yellow triangle pointing at the deck that is ahead
means a little off, and a red triangle with a bar means well off. Hover the gauge
to see which way to nudge, and by how many milliseconds. It needs a beat grid on both decks.

## Section map

The strip above each waveform is the whole song at a glance. A row of section
names (**INTRO**, **BUILD**, **DROP**, **BREAK**,
**OUTRO**) sits over a coloured underline per section, each block sized
by its length in bars and labelled with it (for example **DROP 16**). Faint phrase
lines mark every 8, 16 and 32 bars, so you can see where the next phrase starts. The
intro starts and the outro ends on a phrase line, so their lengths count whole phrases
even when the file has a little silence at the start or a short tail at the end. Every
track is labelled by the same rules, whatever its genre tag says; a part that is none of
these is a plain section, a coloured block with no name. Two-step drum & bass drops are recognised. Below it
the entire track is drawn in your waveform style (3-BAND or RGB) on a faint tint
of the section's colour. What you have already played is dimmed, a line marks
where you are, coloured
triangles along the top edge mark your memory cues, bars along the bottom edge
your saved loops (dim unless active), full-height lines in their colour, each with a
numbered tab at the bottom and a small label (its name, or its pad number), your hot
cues, an orange flag marks the deck's CUE-button cue point and a tinted span marks an active loop. The colours come
from your theme. Clicking a memory cue or saved loop on it jumps there (and you
can drag it to move it); anywhere else, hot cues included, it does nothing — use the
platter or **SHIFT + CUE** to move, and a hot cue's pad or its bar number in the
slide-out list to jump to it.

## Waveform

The big scrolling view. The playhead is the vertical line down the middle; the
track moves under it. The music itself is drawn in one of two styles — **3-BAND**
(bass outermost, mids in the middle, highs and transients in the core) or **RGB**
(fine stripes coloured by the mix playing at each instant) — in your theme's
colours; see [waveforms.md](waveforms.md).

| What you see | What it means |
|---|---|
| Full-height vertical lines | Downbeats — the 1 of each bar |
| Small ticks along the top | The other beats |
| Thin green bars in the middle | Where the vocals are. They grey out when VOX is muted |
| Translucent band with bright edges | The active loop (red if you've nudged the grid) |
| Red hatching with red bars top and bottom | Both decks' vocals will overlap here. A badge in the strip between the decks counts down to it, and a red frame pulses while it is happening. See [Vocal clash](#vocal-clash) |
| Line with a coloured flag (and a name) | A memory cue |
| Bar along the top, outlined or filled with a star | A saved loop (filled and starred: the active loop) |
| Line with a numbered tab | A hot cue, in its colour |
| Dashed line with an arrow | A LOOP IN waiting for its OUT |
| Green glow on a beat | Magnalock |

Height is loudness, so a quiet intro reads short and the drop reads tall. Move
the tempo fader and the waveform squeezes or stretches to match. The green vocal
bars and the red clash hatching come from the track's stem analysis — see
[Vocal separation](features.md#vocals-separation-and-clash-avoidance).

## Disc and BPM ring

The disc turns once per bar, in time with the track. Its outer ring is your
progress: **green** at the start, through yellow and orange, to **red** at the
end, flashing over the last tenth — the deck's **PLAY** light on the
controller flashes with it. On the controller, a playing deck's **IN**, **OUT** and **BEAT SYNC** lights also flash in turn while no loop is showing; a loop keeps the **IN** and **OUT** lights for itself. Behind the number, three soft glows in your theme's waveform colours (bass bottom-left, mids right, highs on top) brighten with whatever is playing under the playhead. The number in the middle is the live BPM; click it
to open the tempo and beatgrid tuner.

## Key chip and Camelot

Under the title is the track's key as a Camelot code — **8A**, **12B** and so
on. Same number, same key; one step around the wheel, or the same number with
the other letter, and it will mix harmonically. The chip's colour matches that
key in the library list, and the library outlines every chip that mixes with
what's on the decks.
