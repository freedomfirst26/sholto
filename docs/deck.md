# The decks

The bottom half: two decks, each with a section map, a waveform, a spinning
disc, and its BPM and key. Everything that moves the music is on the
controller — the screen shows you what's happening. For what each control
does, click the controller icon in the top bar.

## Stems

Sholto splits every track into four parts and groups them into three you can
play with: **vocals**, **instrumental** (bass and everything else), and
**drums**. Drop the vocal out, bring the beat back, all live.

**On screen:** the three chips under the disc — **VOX** (green), **INST**
(red), **DRMS** (blue), in that order. Filled in means you can hear that part; hollow with
coloured text means it's muted. The chips appear only once the stems are ready,
and they show state — they aren't buttons.

Mute stems with pads 1–3 on the SAMPLER page, or solo one with pads 5–7 (press the soloed pad again to bring all three back); ride their levels by holding a deck's **SHIFT** and turning **HI / MID / LOW** (vocals / instrumental / drums). Knob centre is full level; turning left fades the stem to silence. The controller guide in the top bar shows both.

The glow in the middle of the disc is the track's three bands (bass, mid, high) at the playhead. A stem that's down — muted, or turned all the way down — greys the band its knob rides: SHIFT + LOW (drums) the bass glow, SHIFT + MID (instrumental) the mid, SHIFT + HI (vocals) the high. It's back in colour as soon as the stem comes back up. Hover the disc to read which stem is down.

![Deck 1's disc twice: on the left every stem up and the bass glow purple; on the right the drums turned down with SHIFT + LOW, the bass glow grey and the DRMS chip dimmed](../pictures/stem-band-down.webp)

Stems are built in. The first time, Sholto downloads Meta's htdemucs weights (84 MB). The first
analysis of a track takes a few seconds on an NVIDIA graphics card (with the optional GPU pack)
or a minute or two on the processor; after that it's instant. The four files are
cached under `~/.local/share/sholto/stems/` and are uncompressed — budget around
250 MB a track. Beat loops need them too, so a very fresh track won't loop for
the first few seconds.

**Muting takes the part out completely.** A stem keeps its own true loudness, even on a loud master,
so nothing of a muted drum part is left behind in the instrumental. Before using a set of stems Sholto also checks
that it matches the track in level and timing. If it doesn't, you hear the separated parts as
they are, rather than half-muted drums or an echo.

**Tracks split by an older version are split again**, once, the first time you load each one. The deck plays
the original meanwhile, with the stem buttons not ready, exactly as for a new track, and the old
files are replaced only when the new ones are complete. If Sholto can't split the track (the stem
worker isn't installed, say), the old stems are used as they are.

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
still slowing and it changes its mind and comes back up to speed. A deck won't
start until its beat detection has finished.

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

Loops need the track's stems, so without the stem worker none of them start.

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

With Key lock on, moving the tempo fader (or BEAT SYNC, Magnalock, or the
half/double BPM click) changes how fast the track plays but not its key: a vocal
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
track read at twice its speed. The correction sticks to that track.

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

## Beat FX

The FLX4's **BEAT FX** section, at the top right of the controller, is one effect
unit you can put on deck 1, deck 2 or both. It has four effects, all locked to
the track's tempo, and **BEAT** sets a length in beats that means something a
little different for each:

| Effect | What you hear | What BEAT sets | Range (starts at) |
|---|---|---|---|
| **Echo** | Repeats of the music, fading away | The time between repeats | 1/8 to 4 beats (1/2) |
| **Reverb** | A big room around the music | How long the reverb takes to die away | 1 to 16 beats (4) |
| **Flanger** | The classic jet-plane whoosh | How long one whoosh up and down takes | 1 to 32 beats (16) |
| **Filter** | The highs swept away and back again | How long one sweep down and up takes | 1 to 32 beats (8) |

Each effect remembers its own length, so going from Echo to Reverb and back finds
Echo as you left it.

- **FX SELECT ▲ ▼** step through the effects: Echo → Reverb → Flanger → Filter and
  round again. **SHIFT + FX SELECT** steps back the other way.
- **LEVEL/DEPTH** sets how much of the effect you hear against the dry track: fully
  left is dry, fully right is the most effect.
- **FX ON/OFF** switches the effect on and off, and lights while it is on.
  Switching off stops feeding the effect but lets what is already in it ring out:
  echoes keep repeating and the reverb keeps decaying until they fade, rather than
  cutting dead. Changing to another effect while it is on drops the old one's tail.
- **CH SELECT 1 / 2 / 1&2** choose which deck the effect plays on. Move it while the
  effect is on and the deck you took it off rings out the same way.
- **BEAT ◀ ▶** halve and double the length. They are shared with the pad effects
  (Roll, Echo, Trans, Reverb, Flanger and Filter on the PAD FX1 page), so they follow **whichever you touched
  last**: touch anything in the BEAT FX section and
  they change the Beat FX; hold a pad effect and they change that instead.

Sholto starts with Echo selected, half level, on both decks and switched off; CH
SELECT and LEVEL/DEPTH only take effect once you move them. Nothing is kept between
launches.

**On the pads:** the same three effects are also on the PAD FX1 page, one per deck: hold
pad 5 for Reverb, pad 6 for Flanger or pad 7 for Filter, and let go to end it. BEAT ◀ ▶
change the length of the one you are holding. These pad effects are separate from the
Beat FX unit, so you can use both at once.

**Keys:** **F** switches it on or off, **E** / **R** pick the previous / next
effect, **,** / **.** halve / double the length (like BEAT ◀ ▶, they follow
whichever you touched last), **-** / **=** turn the level down / up a tenth, and
**V** moves it on to the next of deck 1, deck 2 and both.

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
  the track plays forward into it with no loop running (not while an optional
  phrase-queued start, off by default, is under way).

**The memory panel.** The memory chip under the waveform shows a pin with the
number of memory cues and a loop with the number of saved loops; click it and the
list slides over the disc, like the tempo tuner. Each row has a colour dot, a cue or
loop icon, the bar and beat, the name, the loop's length in beats, a star for the
active loop and a × to delete. Click a row to jump there; double-click the name to
rename it; click the dot for the eight colours. Esc, a click outside or its × closes
it.

**On the waveform and the overview** you can click a flag or a saved loop's bar to
jump there, drag it to move it (snapped to the beat), drag a running loop's handles
to resize it, and right-click a flag for **Rename**, **Colour**, **Active loop** and
**Delete**.

**Fixing the grid moves them too.** Nudging the beatgrid or changing its BPM moves
every memory cue, saved loop end, hot cue and the cue point with the beat it sits
nearest, so a 10 ms nudge moves them 10 ms, a whole-beat nudge leaves them on the
same sound, and a BPM change keeps each on its beat. Loading or re-analysing a
track never moves them.

Markers dropped with **M** in older versions show as red memory cues.

![Deck 1 with three memory cues (one named "Vocal in"), two saved loops (the starred one active), three hot cues and a running loop, with the memory panel open over the disc and the hot-cue list open on the right](../pictures/memory-cues.webp)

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
means a little off, and a red triangle with a bar means well off. The offset in
milliseconds sits to the right. It needs a beat grid on both decks.

When both decks are playing but on different beats of the bar (deck 1 on beat 3 while
deck 2 is on beat 2, say: the beats are in time but the bars are not), a beat counter
of four blocks appears either side of the gauge, in the warning colour: the wide block
is beat 1 and the lit block is the beat each deck is on. Hover over one to read "Bars
not lined up: deck 1 on beat N, deck 2 on beat M". The counters wait a full beat before
they appear or go, so a moment at a beat edge does not make them blink, and they stay
hidden while the bars line up or either deck is stopped.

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
your saved loops (dim unless active), small triangles along the bottom your hot
cues, an orange flag marks the deck's CUE-button cue point and a tinted span marks an active loop. The colours come
from your theme. Clicking a memory cue or saved loop on it jumps there (and you
can drag it to move it); anywhere else it does nothing — use the platter or
**SHIFT + CUE** to move.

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
| Thin horizontal line | The channel fader's level |
| Green glow on a beat | Magnalock |

Height is loudness, so a quiet intro reads short and the drop reads tall. Move
the tempo fader and the waveform squeezes or stretches to match.

## Disc and BPM ring

The disc turns once per bar, in time with the track. Its outer ring is your
progress: **green** at the start, through yellow and orange, to **red** at the
end, flashing over the last tenth — the deck's **BEAT SYNC** light on the
controller flashes with it. Behind the number, three soft glows in your theme's waveform colours (bass bottom-left, mids right, highs on top) brighten with whatever is playing under the playhead. The number in the middle is the live BPM; click it
to open the tempo and beatgrid tuner.

## Key chip and Camelot

Under the title is the track's key as a Camelot code — **8A**, **12B** and so
on. Same number, same key; one step around the wheel, or the same number with
the other letter, and it will mix harmonically. The chip's colour matches that
key in the library list, and the library outlines every chip that mixes with
what's on the decks.
