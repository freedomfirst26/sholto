# Changelog

Release notes for Sholto. The **Unreleased** section collects everything since
the last tag; when we cut a release it becomes that version's notes and is
pasted into the GitHub Release. Written for DJs, not developers — say what
changed at the decks, not which class moved.

## Unreleased

### New

- **Section colours on the main waveform.** A thin band along the top of each deck's waveform shows the song's sections (intro, build, drop and so on) in the same colours as the section map, scrolling with the track, so you see a build or drop coming on the waveform too. No band until the track's sections are found.
- **Manage your hot cues from a card on each deck.** A tab on each deck's right edge opens it: click the tab to slide out a list of eight hot-cue slots. Click an empty row to set a cue at the playhead; click a set row to rename it (a small X clears the name) or pick one of eight colours, with edits applying as you make them; hover a set row for the X that deletes that cue. A small icon on each set row switches what its pad on the controller does: Play mode (the default: one press jumps to the cue and the deck plays on) or Hold mode (the deck plays only while you hold the pad, then returns to the cue). Esc, clicking away or the tab again closes the card, and the tab only appears while a track is loaded. Hot cues can now carry a name.
- **Remove a wrong vocal bar.** Right-click a green vocal bar on the waveform and choose Not vocals: it disappears, stays gone when you load the track again, and the vocal clash warning stops counting it. Right-click the waveform and choose Restore detected vocals to bring every bar back.
- **Reverb, Flanger and Filter on PAD FX1 pads 5, 6 and 7.** Hold a pad for the effect and let go to end it (the reverb rings out; the flanger and filter ease back to normal); BEAT ◀ ▶ change its length while you hold it, and the deck shows it, like "Reverb 4 beats". Pad 8 still does nothing.
- **Choose where your mix recordings go.** Settings ▸ Folders… has a Recording folder card showing the folder your recordings are saved in (your Music folder to start with), with Change… to pick another, Open folder to see it in your file manager and Use default to go back. When you stop recording, the message now shows the saved file's full path; click it to open the folder. If the chosen folder can't be written to, the recording goes to your Music folder instead and Sholto tells you.
- **Bring the next track in on the phrase (optional, off by default).** Until you turn it on, SHIFT + PLAY is the same as PLAY and starts the deck at once, and T does nothing. To turn it on, put `{ "Features": { "PhraseTransitions": true } }` in `~/.config/sholto/settings.json` and restart Sholto. Then press SHIFT + PLAY on the deck you're bringing in (or T) and it starts on the other deck's next phrase, in time; a countdown in bars shows how long is left. Press again to cancel.
- **A guided tour.** The first time Sholto starts it offers a short tour: an amber pointer shows each part of the screen, you try the moves, and the controller chapter lights the real buttons as you press them. Press F1, or pick Settings ▸ Tour…, to pause, resume or replay any chapter.
- **The system report now shows how close the audio came to dropping out.** Click the status dot after a set: it lists how long the audio callbacks took (typical, 99th percentile, worst) against the 20 ms deadline, how many went over it, and how often the audio woke up late.
- **Key lock.** Change the tempo and the track keeps its key, so a vocal sped up 8 % no longer sounds higher, and the key colours in search stay true. It is on for both decks from the start: turn it off with the lock beside the key, **K** / **Shift + K**, or on the FLX4 with SHIFT + SAMPLER then pad 1. Scratches and backspins still sound like vinyl.
- **Manual loops with LOOP IN and LOOP OUT.** Press IN where the loop should start and OUT where it should end (both snap to the beat). While it loops, IN and OUT move that end to where you are; SHIFT + IN or SHIFT + OUT lets the jog wheel slide that end by hand. SHIFT + 4 BEAT/EXIT (or L) brings back your last loop. Keys I and O do the same on the keyboard.
- **Memory cues.** Save as many cue points on a track as you like with SHIFT + CUE/LOOP CALL ▶ (or M), each in one of eight colours and with an optional name. CUE/LOOP CALL ◀ ▶ (or [ and ]) jump to the previous and next one; SHIFT + CUE/LOOP CALL ◀ (or Backspace) deletes the one you are on. Your old markers show up as red memory cues.
- **Saved loops.** Press MEMORY while a loop is running and it is saved with the track, ready to call back later. Star one saved loop per track as the active loop and it switches on by itself when the track plays into it.
- **Memory cues live in the hot-cue slide-out.** A small switch at the top of the list flips it between your hot cues and the track's memory cues and saved loops. Click a memory cue's bar number to jump there, click its row to rename or recolour it, star the active loop, or delete it. A track with only memory cues or saved loops opens the list on that side by itself. On the waveform you can click a flag to jump there, drag it to move it, and drag the ends of a running loop to resize it; right-click a flag for more.
- **Auto gain.** Every track now plays at the same loudness: Sholto measures how loud each track really is while it analyses it and turns loud masters down and quiet ones up, so you no longer ride TRIM on each new track (TRIM still works on top). A chip beside the key shows how much each deck is turned up or down. It is on from the start; switch it off with Settings ▸ Auto gain.
- **A "?" at the top right opens the tour.** Click it any time for the tour's menu, the same as F1 or Settings ▸ Tour….
- **Bring your own AI assistant.** Connect Claude Code with [one command](https://github.com/freedomfirst26/sholto/blob/main/docs/install.md#connect-an-ai-assistant-optional), then ask it to search your library, load, cue, play and mix on the open app, and it reads back what it did. It is on by default and nothing outside this computer can reach it; the AI assistant switch in Settings ▸ Settings… turns it off.

### Improved

- **The deck now says "Processing stems 40%" while a song's stems are being made**, instead of "separating 40%".
- **Jump to a hot cue from the list.** Each hot cue in the slide-out now shows its bar number: click it to jump there, like a memory cue. The list stays open.
- **Claude can use all your cues.** With Sholto driven from Claude Code, it can now list, save, jump to, rename, recolour and delete memory cues and saved loops, and rename and recolour hot cues.
- **The hot-cue tab shows which cues are set, in their colours.** The closed tab is now the edge of the list itself: eight colour slots and the count on a small nub. Point at it to see the numbered flags, click to slide the whole list out, click the nub to put it back. Row 8 is no longer cut off at the bottom.
- **Hot cues show as a list, so full cue names are readable.** The hot-cue card is now eight rows (slot 1 at the top) instead of pads, and the tab shows how many cues are set.
- **Hot cues in the list show clearer Play / Hold mode icons.** A play triangle means Play; a triangle over a bar means Hold, with proportions fixed so each reads clearly at a glance. Hovering an icon shows what it does.
- **A deck's hot-cue card opens by itself when you load a track with hot cues.** A track without hot cues leaves it closed; close it and it stays closed until the next load.
- **Hot-cue names show on the waveform, and the labels are bigger.** A named hot cue's tab at the bottom of the scrolling waveform now grows to read "number name" (long names are cut with …; if two labels would collide, the earlier one shows just its number). Hot-cue tab text on the waveform and the labels on the overview strip are larger and easier to read.
- **The tour now shows the hot-cue tab.** A new step in the waveform chapter points at the tab on the deck's right edge and says it slides out the eight hot cues.
- **Shift + jog wheel search is half as fast**, so it is easier to land where you want.
- **Hot-cue numbers read on every colour.** Each number in the hot-cue list uses black or white, whichever is easier to read on that cue's colour in the current theme. Themes can set `padOutline` to change the outline of an empty slot's number.
- **Hot cues stand out on the overview strip.** Each hot cue is now a full-height line in its colour with a numbered tab at the bottom and a small dark label (its name, or its pad number) beside it; labels stack upward when cues sit close together. The playhead and memory cues look as before.
- **Genre chips are easier to read.** The genre name and × on a genre chip (Track List strip, search box and Genres rail) are now white instead of pink on the dark pill; the note icon keeps its colour. Themes can set `genreChipText` to change it.
- **The System Report's stats card has icons.** CPU, Memory, GPU, VRAM, where the stems run (a bolt on the GPU) and the graphics card's name each get their own small icon before the label.
- The Layout Wizard shows its two pages as tabs at the top right; click either to jump between them.
- Crates have their own record-crate icon, on the Save as crate button and in the crate list.
- **The scrolling waveform, the overview and the platter now glide.** They used to move in 20 ms jumps and stall every sixth frame, which showed as a faint 10 Hz flicker while a track played; they now follow the audio smoothly every frame.
- **Analyse the songs in your Track List with one click.** The new button beside Save as crate works out the beats and key of every song in the list not analysed yet, in the background; BPM and key fill in as each one finishes, and the same button stops it. It replaces Settings ▸ Analyse whole library: to analyse everything, load All Tracks into the Track List first.
- The auto gain chip beside the key is now hidden by default; hover a deck's title to see its auto gain, or tick Settings ▸ Show auto gain on the decks to bring the chip back.
- **Menus and dialogs now sit on frosted glass.** When Settings, search or any other dialog covers the window, the decks behind it blur softly under a light veil instead of being hidden behind a solid colour.
- **Genre filter chip matches your theme.** The genre pill in search and the Track List now takes your theme's accent colours instead of a fixed teal.
- **Sholto now keeps a log file of every session.** Everything it reports (dropouts, library scans, the controller…) is saved with the time to a file per day in the logs folder, beside the crash logs, so a problem can be looked into after the set. The last two weeks are kept.
- **Section changes at a clear jump in energy stay on the minimap.** When a quiet passage and a much louder one got the same name, they used to show as one long section; now the boundary where the bass or loudness jumps stays, so you can see where it kicks in.
- **The EQ is fully transparent again once all three knobs are back at the centre, and effects stay light after they fade out.** Before, a touched EQ kept filtering for the rest of the track; now it slides back to the untouched sound. A filter sweep, echo tail or roll that dies away into silence no longer leaves the audio doing slow leftover work, and the scrolling waveform draws its beat lines with a fraction of the effort, so long mixes stay smooth.
- **Sholto is 6 dB louder and can no longer clip.** A track at the TRIM centre now plays 6 dB below full scale on master and in your headphones (it was about 12 dB down, so you had to crank the amp). A built-in limiter on both outputs catches anything hotter, so two loud decks with TRIM and EQ pushed up stay clean instead of crackling. The filter and CRUSH sound exactly as before.
- **Stems sound like the track.** When stems arrive the deck no longer turns duller: with every stem up it plays the original, treble and all, and muting drums, vocals or bass still takes out just that part. Stems and 44.1 kHz WAV, AIFF and FLAC files also keep their top end now (they lost up to 8 dB at 16 kHz before).
- **A stray click no longer changes a song's star rating.** An unrated song still takes one click. Once a song has a rating, the first click on a different star only shows the new rating outlined in the accent colour ("Click again to change rating to 4★"); click the same star again within 3 seconds to keep it. Esc, a click anywhere else, scrolling or waiting puts the old rating back. Clearing a rating (clicking its own star) takes the same two clicks. Alt + 0 to 5 still rates at once.
- **The beat squares beside the phase meter are gone.** The strip between the decks now shows just the chain, the timing gauge, the milliseconds and the vocal clash badge, all where they were.
- **A stem you turn down greys its band on the disc.** Mute a stem, or hold SHIFT and turn its EQ knob all the way down, and that band's glow in the middle of the deck's disc turns grey: LOW for drums (the bass glow), MID for the instrumental, HI for vocals. Turn it back up and the colour returns. Hover the disc to see which stem is down.
- **The vocal clash warning only fires when you would hear it.** If either deck's vocals are off (the vocals pad on the SAMPLER page, or turned right down with SHIFT + EQ) or its channel fader is down, there is no clash and any warning clears straight away; it comes back if the vocals come back up while they still overlap.
- **Phrase markers no longer land 4 bars late after an odd-length breakdown.** A drop or breakdown now stays on the bar where the music changes (at most 2 bars of nudging to the beat of the phrase), including changes that fall half a phrase off the usual 8-bar lines.
- **Every popup now closes the same way: Esc, a click outside it, or its close button.** The track actions menu, the tag editor and the audio output picker now share the look of the other popups, with a visible close button. When Sholto itself asks for an output device (first start, or your device is unplugged), a click outside does nothing: pick one or press Cancel.
- **The installer retries a dropped download and leaves your old GPU pack alone if one fails.** It checks every GPU pack file before using it, so a broken download never leaves a half-installed pack behind.
- **Drum & bass gets real DROP labels.** Two-step drops (kick on 1 and the "and" of 3) and drops after a build that keeps its drums are now recognised, so the section map says BUILD and DROP where they are. The intro and outro now start and end on a phrase line, so they read 16 or 24 bars instead of 18, 15 or 12.
- **Hot cues show in their colours** on the waveform and the overview, each with its pad number, instead of looking like plain markers.
- **Your cues stay on the beat when you fix the beatgrid.** Nudging the grid or changing the BPM now moves memory cues, saved loops, hot cues and the cue point along with their beats, so they stay on the kick you set them on.

### Changed

- Windows code removed from the main line; it is parked on branch park/windows.
- **PAD FX1 pads 2 and 3 swapped: pad 2 is now Crush and pad 3 is Roll.** The page now reads Echo, Crush, Roll, Trans from pad 1 to pad 4; the controller guide shows the new order.
- **Sections are now Intro, Build, Drop, Breakdown, Outro or Section on every track; Verse and Chorus are gone.** The genre tag no longer matters, and songs already in your library show the new names the next time you load them.

### Fixed

- **Claude can set the tempo of a synced deck.** After a BEAT SYNC or a phrase transition it was told the deck stayed where it was; now the deck lets go of the lock and plays at the BPM asked for until you nudge it or press BEAT SYNC. Your tempo fader never makes it jump: it takes over again once you move it past the new tempo, also after you load the next track.
- **Muting the drums now really removes them.** On loud tracks about half of the drums kept playing with the drums muted, and on some tracks the whole song echoed. Each part now plays at its true level, and Sholto checks that the parts match the track before it uses them together.
- **Tracks split into stems before this version are split again the first time you load them.** It happens in the background, one track at a time as you load them; until it is done the deck plays the original track and the stems show as not ready.
- **Click the chain between the decks to turn Magnalock off.** Off, the platter moves the deck freely and it stays where you put it: no snap, no hold on the wheel, no green glow. BEAT SYNC still locks when you press it. Click the chain again to turn it back on; Sholto remembers your choice.
- **Halving a loop now stops at 1/32 of a beat.** Keep pressing CUE/LOOP CALL ◀ and the loop holds at its shortest musical length instead of shrinking to a buzz; it never lets go of the track.
- **The Echo pad on PAD FX1 no longer looks dead.** Pad 1 is now always lit on that page, like the other pad effects (pads 2 to 7), instead of only while you hold it.
- **Headphones MIX turned fully to CUE now plays only the deck you cued, even with MASTER CUE on.** Before, MASTER CUE kept the master in your headphones at the CUE end; now you hear only the cue there and only the master at the MASTER end, as on Rekordbox. Until you first turn the knob after starting Sholto, MASTER CUE still adds the master.
- **Loading the track that is already on a deck leaves the deck alone.** Press LOAD again for the same song and nothing restarts: it keeps playing, with no "Press again to confirm load", and your loops, cues, stems and tempo stay as they are. After you re-analyse a track, loading it again on a stopped deck still picks up the new beats.
- **Auto gain no longer jumps on a track that is already playing.** Start a brand new track before Sholto has finished analysing it and its level now eases up or down over a few seconds instead of stepping.
- **SHIFT no longer sticks if the controller's USB cable drops while you hold it.** Before, pads could delete hot cues after it reconnected, until you pressed SHIFT again.
- **Tuning the BPM and then pressing Reset puts every cue and loop back where it was.** Cues late in a track used to come back a beat or more early, and a BPM change could turn a saved 4-beat loop into 3 or 5 beats; saved loops now always keep their length in beats.
- A cue you save just before you nudge the grid or change the BPM now moves with the grid like the others.
- **The optional phrase-queued start (off by default) no longer lands a phrase late or early when a deck sits exactly on a phrase line.** A track cued on the line now comes in on that line.
- **One very long recording no longer uses up memory for the rest of the session.** Loading a mix of an hour or more used to keep several GB in use until you restarted Sholto, and could stop M4A songs loading afterwards; now that memory is given back.
- **No more small click when the stems arrive on a playing deck** with Key lock on and the tempo moved.
- The hot-cue tab is back on the deck's right edge (the cue chip under the waveform is gone).
- **First-run Folders panel: Continue no longer stays dead without a word.** After you pick a music folder the analysis folder now always gets a default, and if either folder has a problem the panel says why in red under it.
- A cue you add, rename or delete while the same track is on both decks now shows on both decks straight away.
- **SHIFT on either deck now counts.** SHIFT plus a hot cue pad on the other deck deletes instead of previewing out loud. If you have turned on the optional phrase-queued start, holding one deck's SHIFT and pressing the other deck's PLAY queues that deck instead of starting it at once.
- **Memory cues are called in track order.** Save a cue and then an earlier one, and CALL ▶ and the memory list now follow the track straight away instead of only after a reload.
- **Marking a green bar Not vocals just before loading the next track is no longer lost.** The change is saved for the song you made it on.
- **Magnalock no longer lets go, or jumps a deck the wrong way, when the decks are held about half a bar apart.**
- Moving LOOP OUT behind the playhead of a playing deck can no longer throw it back out of the loop.
- The installer checks the Sholto download against the checksum GitHub publishes, and changes nothing when it does not match.
- Green vocal bars no longer mark hi-hats, synth stabs and other sounds that leaked into the vocal stem, and a track with almost no vocals no longer gets bars from its faintest bleed.
- **Drops and builds on the phrase strip start in the right place.** A drop is now marked from the bar where the bass comes in (not 16 bars late), and a build covers the whole riser before it instead of a short stub. Tracks no longer fail to get section labels when the last section is one bar long.
- **Loading a track or its stems no longer makes the other deck stutter.** Loading onto one deck while the other plays, or the moment its stems arrive, could freeze the audio for a split second mid-mix (worst when the computer was short of memory). Loads now reuse the memory of the track they replace instead of grabbing hundreds of megabytes each time, and the switch to stems happens on the exact sample with no gap.
- **Magnalock holds through a loop, and your nudges in it stick.** A locked deck that starts looping stays locked to the other one's tempo; nudge it with the jog wheel inside the loop and it stays nudged, and when the loop ends the lock keeps it there instead of snapping it back. A locked pair also no longer jumps 20 ms forward and back now and then when the lock is made.
- **Cueing the other deck no longer changes the tempo of the deck that's playing.** Tapping CUE on the waiting deck in time with the playing one could make Magnalock snap the wrong way: the playing deck took the cued deck's tempo (174 dropped to 172 mid-mix). Now the deck that was already playing always leads, and the deck coming in follows.
- **A drum fill no longer breaks a drop in two on the section strip.** A one- or two-bar fill in the middle of a drop used to show up as a short BUILD between two DROPs; the drop now stays one DROP. A breakdown that drops the kick and bass and only lifts at the very end now reads BREAKDOWN instead of BUILD.
- **A pitched deck keeps its sparkle.** Off the tempo centre, while syncing, scratching or backspinning, the hi-hats and cymbals used to lose up to 3 dB and pick up a faint grainy edge; they now sound as bright and clean as at the track's own speed, and a fast backspin no longer throws whistles. Scratches and the jog wheel feel exactly as before.
- **The EQ and TRIM knobs' centre click on the DDJ-FLX4 is now exactly flat.** It sat a hair above (+0.07 dB on each EQ band, a touch of trim), so a deck you hadn't touched was never quite the file itself.
- **Winding the jog wheel back no longer catches.** A steady turn of the platter now plays at a steady speed. Before, the speed wobbled about ten times a second (by up to a tenth on a slow wind), which a backward wind made easy to hear as small hitches. Forward winds, scratches and stopping the platter by hand feel the same as before.
- **The headphones MIX knob on the DDJ-FLX4 now works end to end.** Fully to CUE you hear only the deck(s) you cued, fully to MASTER only what the crowd hears, and in between a smooth blend of the two. Before, the knob was ignored, so the other side stayed in your headphones at both ends.
- **The jog wheel nudges a looping deck again.** With a loop running (say after pausing and pressing PLAY again), turning the side ring or SHIFT + the platter did nothing, so the loop couldn't be lined back up with the other deck. Now it moves the deck earlier or later inside the loop, and the loop keeps its start and end.
- **A loop now holds with Key lock on and the tempo off centre.** Halving a loop (½×) after the playhead had passed the new loop end, or a Magnalock snap while looping, let the track play on past the loop end instead of jumping back. The playhead now drops back into the loop at the same point in the beat, and Magnalock leaves a looping deck alone.
- **With the optional phrase-queued start turned on, SHIFT + PLAY on the DDJ-FLX4 now queues the next track.** It was listening for the wrong signal from the controller, so the button did nothing.
- **The tempo fader's centre click now plays at exactly the track's own speed** (it ran 0.05 % fast).
- **The tour's Back button goes back again.** On a card whose part of the screen isn't showing yet (an empty deck, a closed search), Back skipped forward to where you were, so it seemed to do nothing; it now goes to the card before. Back is greyed out where there is nothing to go back to.
- **The installer no longer ends on "Done" when it could not install ffmpeg.** It now ends by saying the tools are not ready and to run it again once the problem is fixed.

### Housekeeping

- **Changed: Windows is no longer built or tested in CI or releases.** Releases are Linux only for now. The private-name check also no longer runs on GitHub.
- **The website has new pages for DJs coming from rekordbox, DDJ-FLX4 owners on Linux and anyone after stems on Linux, plus a fair Sholto and Mixxx comparison.** Links to the site now show a picture card when shared.
- **One installer, `sholto-setup`, now sets Sholto up on Linux.** It installs the tools Sholto needs; run it again any time to re-check them.
- Groundwork so Sholto could run on other systems later; Linux is the only supported system.
- A developer test tool can play a tone on one output channel at a time, to check which socket each channel reaches.
- The automated tests moved to a newer test framework.

### Docs

- **The vocal clash warning, explained.** The deck guide has a new Vocal clash section, with pictures, that says what the red hatching, the countdown badge and the grey "no vocal map" chip mean, when a clash counts (only when you can hear both decks singing) and how to get out of one.

## v1.4.2 — 2026-12-18

### Added

- **The installer puts Sholto in your app menu.**

### Changed

- **The website, README and install guide say how to run Sholto after installing.**

### Fixed

- **The one-line installer no longer fails when run without a terminal.**

## v1.4.1 — 2026-12-18

### Fixed

- **The window could stay blank on start with some NVIDIA drivers.** Sholto no longer uses Vulkan by default. Set SHOLTO_RENDERER=vulkan to opt back in.

## v1.4.0 — 2026-12-18

### Licence

- **Sholto is now GPL-3.0-or-later**, with a commercial licence available for those who want to ship it on other terms. This applies from v1.4.0; v1.1.0 to v1.3.0 were released under PolyForm Shield 1.0.0 (earlier releases under the licences listed in docs/license.md). Using Sholto is still free for everyone, paid gigs included.

## v1.3.0 — 2026-12-17

### New

- **Stem separation is built in.** There is no separate program to install any more: the first time you split a track, Sholto downloads Meta's separation weights (84 MB) and prepares them on your computer. On a PC with an NVIDIA card and the optional GPU pack (about 2 GB, offered by the installer) a song takes about ten seconds; without it, a minute or two on the processor.
- **Stems status on the deck.** Under the disc, a small chip shows where stem separation is (queued, separating with a percentage, loading, failed, or not installed) until the stem buttons appear. The track list's progress bar also keeps running while the stems load, instead of stopping early.
- **Vocal clash warning.** When both decks' vocals will overlap, that stretch is hatched in red on both waveforms and a badge between the decks counts down to it; a pulsing red frame shows while it is happening. A muted vocal shows as a dashed outline, and a deck without its stems analysed shows a grey "no vocal map" chip.
- **Star ratings.** Every song can have 0 to 5 stars, in a Rating column in both the Track List and the search results. Click a star to rate it, click the same star again to clear it; Alt 0 to Alt 5 rates the highlighted song, and "Rate…" in a song's actions menu waits for a number 0 to 5. Click the RATING heading to sort (unrated songs go last). Ratings are kept in Sholto's library, not written to your files; a rating already in a file (MP3 POPM) is picked up on scan when the song has none yet.
- **Search has columns.** Artist, Track, Genre, BPM, Key and Time each get their own column; click a heading to sort (again to flip), drag the dividers to resize (double-click a divider to reset; widths are remembered). Typing a new search returns to best match first.
- **Send all search results to the Track List.** A list button beside the result count (or Ctrl Shift L, or "Add all results to Track List" in a song's actions menu) adds every result in the order shown, skipping songs already there, and says how many it added. A big "Add all N to Track List" button also sits at the bottom right of the panel.
- **Make crates and tags from search.** A "+" beside CRATES and TAGS in the side list makes an empty one (type a name, Enter to create, Esc to cancel). A song's new "..." key (or Ctrl Enter) opens its actions menu, which now has "New crate…" and "New tag…" that make one and put that song in it.
- **The search grows with the window.** On a big or full-screen window the search panel fills about 90% of the width and 85% of the height, and Artist and Track take the extra room.
- **The Track List has a Genre column** and sorts by any column heading: Artist, Track, Genre, BPM, Key or Time. Click again to flip the direction; an arrow shows the active column. The sort is kept when you restart, and dragging a song goes back to your own order.
- **The system report shows your graphics card.** On a PC with an NVIDIA card, click the resources dot to see the card's name, how busy it is, its video memory, and whether stems are running on the graphics card or the processor. CPU and memory figures sit beside it.

### Improved

- **Beat detection uses your NVIDIA graphics card when the GPU pack is installed:** a track's beats in about a second.
- **A much smaller install.** The Python tools that used to be needed for stems (several gigabytes) are gone. Stems you already made are still used.
- **Crush is much easier to hear.** It now starts at about 5 bits and an eighth of the sample rate, fully wet, so it is obvious on any track the moment you hold the pad.
- **Bolder section strip.** The coloured bar over each song's overview is twice as thick, and every section kind (intro, verse, chorus, drop, breakdown, build, bridge, outro) has its own clearly different colour in every bundled theme.

### Fixed

- **Holding CUE starts a track that has not played yet.** On a freshly loaded song, holding CUE plays from the first beat while you hold it and returns and pauses when you let go (press PLAY while holding to keep it playing), instead of only setting a cue point.
- **Changing the tempo range no longer changes the tempo.** Shift + BEAT SYNC steps the range (6, 10, 16, wide) and the deck keeps its exact BPM, a Magnalock included. The fader is ignored until you move it across the current tempo, then it takes over again.
- **The magnet lock comes back.** If a jog touch or a tempo-fader move broke the lock while the decks were still in time, it stayed off; it now re-locks once you let go. A single-step wobble of the tempo fader no longer breaks it, and the green "in time" light agrees with the phase meter.
- **BEAT SYNC no longer rewinds when pressed repeatedly.** It moves the shortest way to the other deck's bar, does nothing when already in time, and only matches tempo when the other deck is paused.
- **BEAT arrows retime a held Roll at once,** without letting go and pressing again.
- **Pressing CUE no longer plays the cued deck out of the speakers on the DDJ-FLX4.** The headphone channels were wired to the wrong outputs on Linux.
- **Cueing no longer makes the speakers louder.** With the DDJ-FLX4 on Linux, headphone CUE used to leak into the master output; the headphone channels now stay on the headphones.
- The Continue button in the folder picker (and every other main modal button) now has white text on its colour instead of black, in every theme.

## v1.2.0

### New

- **The audio output picker recommends your controller.** Its row gets a green tick and "RECOMMENDED", and an amber warning shows when you highlight another sound card while the controller is connected, because playing master and headphones from two cards makes them crackle.
- **Only the 3-BAND waveform can be chosen for now.** The RGB style is still listed in the Layout Wizard but greyed out ("Coming later"), and a saved choice of RGB loads as 3-BAND. The RGB card says its colours are Rekordbox's red, green and blue rather than your theme's.
- **The controller's lights and meters work.** Each channel's level meter follows that deck's sound (green, orange, red as it gets louder), the PLAY light and the BEAT SYNC light are both on while a deck plays, the IN and OUT lights are on while a loop is running, and the track-loaded light shows which decks hold a track.
- **The TRIM knob works.** Turning it sets the deck's input level before the EQ: centre is no change, all the way left is silence and all the way right boosts by 12 dB. The on-screen controller guide describes it.
- **A phase meter shows whether the decks are really in time.** A strip between the two decks has a four-block beat counter for each deck and a marker in the middle that shows how far apart their beats are: a green circle when in time, a triangle pointing at the deck that is ahead when off, with the offset in milliseconds beside it. The chain icon now has two looks: open when the tempos match, and closed on a green disc once the decks are locked. Touching a jog wheel or the tempo slider, or the beats drifting apart, opens it again.
- **BEAT SYNC now works.** Press SYNC on a deck and it matches its tempo to the other deck and slides itself so the beats land together. The tempo slider then leaves the matched tempo alone until you move it back to the position where the tempo was matched, so a touch of the slider no longer knocks the decks out of sync. Tiny tempo differences (under a hundredth of a BPM) are matched too.
- **A dropout light shows when the sound tears.** Next to the resources dot at the top right there is now a small bolt. It is grey while the sound is clean, flashes red for a moment whenever the audio rips or crackles, and shows how many tears there were in the last minute; hover it for the count and the time of the last one. On Linux it also listens to PipeWire, which is where most dropouts are caught. It only counts tears you can plausibly hear: a hiccup that the sound system's own buffering hides is written to the log but not shown, and one tear is never counted twice.
- **The installer sets up real-time audio on Linux.** PipeWire only runs the sound at real-time priority if you are in the group your distro's PipeWire settings name (`pipewire` on Ubuntu and Debian), and without it the music can drop out whenever the computer is busy. `install-deps.sh` now checks, explains in one line and asks before adding you (`sudo usermod -aG`, then log out and back in); `--yes` or a script run only prints the command. `--verify` reports it, and Sholto's system report has a new **Real-time audio** line that shows whether it is working and, if not, the exact command to run.
- **The controller guide names PAD FX1 pads 3 and 4 Crush and Trans.** The PAD FX1 button's card still said pads 3-8 do nothing; it now reads pad 1 Echo, pad 2 Roll, pad 3 Crush, pad 4 Trans, and the pad cards use the same names.
- **The CUE button sets and uses a cue point, like Rekordbox.** Paused away from the cue point, CUE sets it where you are (snapped to the beat); paused on it, hold CUE to play from it and let go to jump back and pause (press PLAY while holding to keep playing); while playing, CUE jumps back to the cue point and pauses. Until you set one it is the track's first downbeat. It is remembered per track, shows as an orange marker on the waveform and the overview, and the CUE light blinks when the deck is paused away from the cue point and lights when it is on it. Shift + CUE still restarts the track; hot cues are unchanged.
- **BEAT JUMP pads jump in bars, in back and forward pairs.** On the BEAT JUMP page, pads 1 and 2 jump 4 bars back and forward, pads 3 and 4 jump 8 bars, pads 5 and 6 jump 16 bars and pads 7 and 8 jump 32 bars. A jump past the start or end of the track stops there. Shift + pad 7 or 8 still halves or doubles every pad's jump. The on-screen controller guide matches.
- **Trans, a beat gate, on PAD FX1 pad 4.** Hold the pad and the deck is chopped on and off in time with the beat grid, a quarter of a beat at a time; let go and the track plays on. The chops stay locked to the beat wherever you press, and a small icon shows on the deck while it is on.
- **An icon shows on the deck while an effect is on.** Hold echo (PAD FX1 pad 1) and a little three-dots echo icon appears at the top right of that deck's waveform; hold roll (pad 2) and a loop-arrow icon appears. Each goes the moment you press and leaves the moment you let go; hover it for the name.
- **A Crush effect on PAD FX1.** Hold pad 3 on the PAD FX1 page to crush a deck into gritty lo-fi, a bitcrusher that drops the bit depth and sample rate together, like CRUSH on Pioneer and Rekordbox. Let go and the track comes back clean. The pad is always lit.
- **Search knows your genres.** Sholto reads each song's genre from the file (the same one Rekordbox shows). Type a genre to find it, see it on every result, and pick one from the new GENRES list in search's side list to show only that genre, with counts, or add all its songs to the Track List.
- **A second dot at the top shows how hard your computer is working.** Next to the setup dot (now with a little sliders icon), a chip icon and dot turn amber when the CPU has been above 70% for a few seconds or free memory drops under 20%, and red above 90% or under 10%. Hover it for the numbers. Linux only for now.
- **Clicking a crate, tag or the Track List in search replaces the filter.** Clicking a different item swaps the current chip for it instead of stacking, and clicking the one already in the box takes it off. Text you typed stays.
- **An X in the search box clears the search.** Click the × at the right end of the box to empty what you typed and take off every crate and tag chip in one go. Search stays open with the cursor in the box. It only shows when there is something to clear.
- **Search shows your Track List, and you can save it as a crate.** The Track List is now pinned at the top of search's side list, above the crates, with its song count; click it to search only the songs in it. A new **Save as crate** button on the strip above the main list copies the list, in order, into a new crate (named for today's date, which you can change first). The list itself stays as it is.
- **The pads on your DDJ-FLX4 do their real jobs.** HOT CUE saves up to eight cues per track, snapped to the beat: press a saved pad to jump there, hold it on a paused deck to preview (press PLAY while holding to keep going), and Shift + pad deletes it; cues come back when you load the track. PAD FX1 echoes while you hold pad 1 and rolls while you hold pad 2. BEAT JUMP jumps 1, 2, 4 or 8 beats back or forward, and Shift + pad 7 or 8 halves or doubles how far. SAMPLER mutes the vocals, instrumental or drums on pads 1–3 (they no longer do that on the HOT CUE page) and solos them on pads 5–7. Shift + BEAT JUMP opens BEAT LOOP, whose pads loop 1/4 to 32 beats; Shift + HOT CUE, PAD FX1 or SAMPLER open pages that stay dark for now. The pads light to show what is on, and the on-screen controller guide explains every page.
- **Sholto runs on Windows.** 64-bit Windows 10 and 11 are supported alongside Linux. Install with one line in PowerShell (`irm https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.ps1 | iex`): it fetches the new Windows zip from the release (`sholto-windows-x64.zip`), installs ffmpeg, Beat This! and demucs for you, and adds Sholto to the Start menu, no admin rights needed. Your DDJ-FLX4 works over USB through Windows' own MIDI (WinMM). Your library lives in `%LOCALAPPDATA%\sholto` and your own themes in `%APPDATA%\sholto\themes`. Sending the master to separate speakers is still Linux only. See [docs/install.md](docs/install.md#windows).
- **Cue a deck in your headphones from the keyboard.** Press C to turn headphone cue on or off for Deck 1, Shift + C for Deck 2, just like the controller's headphone buttons.
- **Choose where Sholto keeps its analysis files.** Settings ▸ Folders… (it replaces Settings ▸ Music folder…) has two rows: your **Music folder** and an **Analysis folder** for the separated stems (about 175 MB per track). A new install suggests a "Sholto Analysis" folder next to your music; if you are updating, you see the panel once and can keep the current folder or pick another. Pick a bigger drive and Sholto moves your existing stems there, with progress, and your tracks stay analysed. If the drive isn't connected at start, Sholto asks again and leaves stems off instead of filling your main drive. The Folders panel and the output device picker never open at the same time. See [docs/library.md](docs/library.md#folders).
- **Add to the Track List, or load a deck, right on the row.** In search, the highlighted or hovered song shows a key for each deck (an arrow and the deck number; the deck a load goes to is filled in) and one for the Track List. A crate or tag shows an add box on hover, and the Track List at the top of the side list washes violet and shows how many songs just landed.
- **Record your mix.** A round record button at the top right records everything you play to a WAV file in your computer's Music folder (not your library folder); while it records the dot turns red and the time recorded counts up beside it, and when you stop, a message names the saved file.
- **Analyse the whole library.** Settings ▸ Analyse whole library… works out beats and key for every song not analysed yet, in the background, showing how far it has got and a summary when done. Settings ▸ Cancel library analysis stops it.

### Improved

- The held magnet lock between the decks is now called **Magnalock** in the tooltips, the controller guide and the docs.
- The 3-BAND waveform has smooth, anti-aliased tops while the kick fronts stay sharp and vertical.
- **Beat detection is built in.** No Python install is needed for beats any more, and analysis is faster on computers without an NVIDIA card. The beat model (81 MB) comes with the download, or is fetched the first time it is needed.
- **The jog wheel is now 1:1.** A full turn of the platter moves the music by one turn of a 33⅓ rpm record (1.8 seconds), where before it moved about 4.5 times as far, and letting go of a spin no longer adds a boosted fling: the deck just carries on from where your hand left it. The Backspin time and distance knobs no longer do anything.
- Holding Shift on either deck now lets the EQ knobs fade the stem volumes (vocals, instrumental, drums) on whichever deck you turn.
- The strip between the decks (chain, bar counters and timing gauge) now shows only while both tracks are playing, so it no longer distracts when they are not.
- Magnalock now holds its lock: once the decks snap, the follower stays slaved to the other deck's tempo and gently stays in phase, and the phase meter stays green until you grab the jog, move its tempo fader, pause, loop, or beat-jump only one deck.
- **Magnalock snaps by itself in the middle.** When the phase meter's centre dot stays within about 40 ms of the downbeat for a moment, the decks snap bar to bar with no jog release needed.
- **Magnalock snaps more easily.** Tempos within 4% (was 1%) now count as close enough, the chain icon opens at the same 4%, the beats may be up to half a beat apart, and the snap fires 150 ms after you let go of the jog (was 180 ms).
- The 3-BAND waveform has smooth, anti-aliased tops while the kick fronts stay sharp and vertical.
- **The jog wheel is now 1:1.** A full turn of the platter moves the music by one turn of a 33⅓ rpm record (1.8 seconds), where before it moved about 4.5 times as far, and letting go of a spin no longer adds a boosted fling: the deck just carries on from where your hand left it. The Backspin time and distance knobs no longer do anything.
- Holding Shift on either deck now lets the EQ knobs fade the stem volumes (vocals, instrumental, drums) on whichever deck you turn.
- The strip between the decks (chain, bar counters and timing gauge) now shows only while both tracks are playing, so it no longer distracts when they are not.
- Magnalock now holds its lock: once the decks snap, the follower stays slaved to the other deck's tempo and gently stays in phase, and the phase meter stays green until you grab the jog, move its tempo fader, pause, loop, or beat-jump only one deck.
- **Magnalock snaps by itself in the middle.** When the phase meter's centre dot stays within about 40 ms of the downbeat for a moment, the decks snap bar to bar with no jog release needed.
- **Magnalock snaps more easily.** Tempos within 4% (was 1%) now count as close enough, the chain icon opens at the same 4%, the beats may be up to half a beat apart, and the snap fires 150 ms after you let go of the jog (was 180 ms).
- The 3-BAND deck waveform is drawn pixel-sharp and zoomed in to Rekordbox's scale (one slice per screen pixel), so each kick is a solid blue block with a hard front to line the grid up to.
- **The deck waveform now looks like Rekordbox's 3Band: bass blue, mids amber, highs white, and every kick a blue triangle with a sharp front, so you can line the beat grid up by eye.** This is the 3-BAND style, the only one you can pick for now.
- **Beat grids line up with the kicks.** Tempo is now measured from every beat in the track, not an average that stray detections pulled up by 0.2 to 0.3 BPM, so the grid no longer slides off the music. Tracks are re-analysed the next time you load them. Grid shifts you made by hand were made against the old grids and are no longer applied: re-check those tracks.
- **No more red ticks on the waveforms.** The dropout counter at the top stays; the thin red lines that appeared on a deck's waveform where the sound tore are gone.
- **The top-bar dots open the system report.** Click the green controller dot or the resources dot (CPU and memory) to see how the system is doing, whatever colour they are. The two dots now sit side by side, with the dropout bolt next to them.
- **Beat loops now start on the big bar line.** A beat loop snaps to the nearest downbeat (beat 1 of a bar) instead of the nearest beat, and keeps the length you picked. If that bar line is just ahead of the playhead, the loop kicks in as you reach it.
- **Audio holds up better while your computer is busy.** On Linux the sound now runs at real-time priority, and track analysis (beats, key, stems, and the whole-library analysis) runs at the lowest priority, so a busy computer no longer fights the music for the CPU. "Analyse library" pauses while either deck plays and carries on when you stop; the track you just loaded is still analysed. Once a minute the log shows how many sound buffers arrived late and how long garbage collection paused.
- **The Track List strip no longer repeats the song count.** With a single source chip (like "♪ 5 songs" or one crate) the purple total beside it is gone, since the chip already says it; with several chips, the total stays. "Save as crate" is unchanged.
- **The effect icons on the deck are bigger and easier to see.** The echo, roll, crush and trans icons, and the effect length beside them (like "Roll 1/4"), are about twice the size and sit on a solid black chip, so they stand out over any waveform colour.
- **Stems now run vocals, instrumental, drums.** The chips under the disc read VOX, INST, DRMS, SAMPLER pads 1–3 mute them (5–7 solo them) in that order, and Shift + HI / MID / LOW sets their levels in that order too. The on-screen controller guide matches.
- **The BEAT ◀ / ▶ buttons on your DDJ-FLX4 now set the length of Roll, Echo and Trans.** ◀ halves the length of the effect you used last and ▶ doubles it (Roll and Echo up to 4 beats, Trans up to 1 beat), and the deck shows the effect and its length, like "Roll 1/4". They used to move the beat grid by a whole beat; that is now Shift + BEAT ◀ / ▶.
- **Song analysis uses your graphics card and no longer swamps the computer.** Finding the beats now runs on an NVIDIA GPU when one is set up (the installer does this for you), and only a few songs are analysed at once instead of a pile that slowed everything down.
- **Search shows what is already in your Track List.** A song in the list has its add key greyed out ("Already in Track List") and a Track List mark at the far right of its row; a song not in the list shows nothing there. Both update as you add and remove songs.
- **Deck slots in search show at a glance which decks are loaded.** An empty deck is dark and faint, a loaded one is filled in its deck colour with a play or pause mark and its time, and the deck a load goes to has a bright edge and a notch; an empty one says "empty · loads here".
- **A clearer empty Track List.** When the list is empty it shows an add row above two faded rows and says how to fill it: click the add row to open search, then click the list button on a song. It sits centred in the Track List at any window size and shrinks in a small window instead of crowding the decks.
- **Search is mouse-only by default.** Inside search, only typing, Esc to close and Space to open work from the keyboard; Enter, Shift + 1 / 2, the arrow keys, Tab, Ctrl + L, Ctrl + Del, Ctrl + Z and Backspace-to-remove-a-filter do nothing, and the key hints are hidden. Switch the keys back on with `KeyboardShortcutsEnabled` in the search options.
- **The warning when loading over a playing deck is now one short line.** It reads: Press again to confirm load.
- **The system report is easier to read.** A headline at the top says at a glance whether everything is fine; each feature shows an icon and Ready, Fallback or Not available in one even list, a feature running on its fallback no longer looks broken, and install commands have a Copy button.
- **Backspins and fast scratches sound cleaner.** Playback speed now tops out at 8x, changes smoothly across each buffer instead of in steps, and is filtered beyond normal speed, so fast spins no longer buzz or alias.
- **A BEAT LOOP pad resizes the loop that is running.** On your DDJ-FLX4's BEAT LOOP page, a pad of another length now changes the running loop to that length from the same start instead of ending it; the pad of the loop's own length still ends it, and the 4 BEAT button still turns its loop on and off.
- **The audio output picker lists your controller first, so you can send the master mix back to it after picking speakers.**
- **Before upgrading your library to a new version, Sholto now saves a full copy of it beside the original (`library.db.bak-…`), keeping the last three.**

### Fixed

- **The beat grid no longer drifts away from the kicks on tracks with breaks and fills.** The tempo was being misread on some drum and bass tracks (a steady 175 read as 175.7, so the grid slipped a beat every minute and a half). The tempo is now fitted across the whole track, and tracks analysed before this are re-analysed the next time you load them. The analysis also keeps the beat detections and writes one log line per track saying how well the grid sits on them.
- **The beat grid no longer drifts away from the kicks on tracks with breaks and fills.** The tempo was being misread on some drum and bass tracks (a steady 175 read as 175.7, so the grid slipped a beat every minute and a half). The tempo is now fitted across the whole track, and tracks analysed before this are re-analysed the next time you load them. The analysis also keeps the beat detections and writes one log line per track saying how well the grid sits on them.
- **Effect chips on the deck clear when you let go of the pad.** The "Echo 1/2" length chip now shows only while echo, roll or trans is held (and for a moment after you change the length with BEAT), and an effect pad released while Shift is down no longer sticks.
- **Search counts match what a click shows.** Crates and tags whose tracks are missing from your library now show 0 instead of a stale number, and clicking a tag no longer jumps the side list to the top or moves that tag up.
- **The main list shows your Track List songs right at start.** The strip already said "4 songs" while the list stayed empty until the music folder scan finished; the rows now come straight from the library database (title, artist, BPM, key, time) and the scan only refreshes them.
- **Sholto opens in your saved theme.** The window used to show the green default for a second or two and then flip to your theme; the very first frame now already wears it.
- **In search, All Tracks no longer shows 0 when a crate or tag is picked.**
- **A crash now leaves a log behind.** If Sholto ever closes because of an error, it first writes what went wrong to a crash log file, and the next time you start it, it prints where that file is so you can send it in with a bug report.
- **The controller's LOAD buttons load the track highlighted in the library, even while search is open.** Loading from the keyboard or the search box still loads the search result.
- **Search filters read the way you typed them.** A BPM range typed high to low (bpm:128-124) now shows as 124–128, a key that isn't on the Camelot wheel (key:13A) is searched as plain text instead of becoming a key filter, and the other deck's track says "on the other deck" instead of "playing now", since it may be paused.
- **A song added to the Track List while Sholto is still starting up is remembered.** Before, it showed in the list but could be missing next time you opened Sholto.

## v1.1.0

### Licence

- **Sholto moves to the PolyForm Shield License 1.0.0.** Free for everyone, including paid gigs, streaming, teaching, and clubs or bars running it for their DJs. Anything that competes with Sholto (selling copies, rebranding, hosting it, or bundling it with hardware or another product) needs a commercial licence: open an issue at https://github.com/freedomfirst26/sholto/issues. Earlier releases keep the licence they shipped with (v0.1.0 and v0.2.0: PolyForm Noncommercial 1.0.0 with a free grant for individuals; v0.3.0 and v1.0.0: Business Source License 1.1). See [docs/license.md](docs/license.md).

### New

- **Sholto has a system tray icon.** The same tri-colour S as the window. Click it, or choose Show Sholto, to bring the window forward; Quit closes Sholto. Closing the window still quits. On a desktop without a tray, nothing changes.
- **Search ranks tracks by how well they fit your mix.** Press Space and the list is sorted against the deck you're not loading into: green for a good key and tempo match, amber for usable, grey for a clash. Find tracks by initials, `bpm:128`, `key:8a` or `#tag`; click a row's list mark to add it to the Track List or take it out, and see your crates and tags beside the results. Shift+1 / Shift+2 load straight onto a deck; LOAD on the controller loads the pick.
- **Search loads into three places: Deck 1, Deck 2 and the Track List.** Ctrl+L adds the highlighted song, crate or tag to the main view's Track List and keeps search open; loads add and never replace, the strip above the list shows the sources (× removes one), and the list survives a restart. Esc on the main view now only closes the tuner.
- **The violet list mark on a search row adds the song to the Track List, or removes it.** It replaces the shortlist and the Q key: the mark shows a tick (≡✓) while the song is in the list, Ctrl+L does the same on the highlighted row, the row flashes when it is added, the footer counts the list, and any songs you had shortlisted move into the Track List the first time you start.
- **Click a crate or tag in search to narrow the list to it, ranked by what fits the playing track.** Picks become chips in the search box and stack; Backspace or the × takes one off. Chips only narrow search.
- **The search header shows both decks.** The two deck slots now carry a platter that spins with the music, a ring of the time left (red in the last 45 seconds), the title, key, BPM and time. The deck a load goes to is washed in its colour. Click a slot to load onto it. An amber warning shows when the deck you would load onto is playing, and red "again to replace" after the first press.
- **Undo a load.** Ctrl+Z within 10 seconds of loading puts the previous track back on that deck, paused where you replaced it.
- **The section map shows the whole track.** The strip above each waveform is taller: section names over a coloured underline, and below them the entire song drawn in your waveform style (3-BAND or RGB) with the played part dimmed, and your cues and loop marked on it.
- **An empty deck shows a ghost vinyl.** With no track loaded, the platter is drawn as a faint outline of a record, so you can see at a glance which deck is waiting for a load.
- **The deck disc glows with the music.** Behind the BPM, soft bass, mid and high glows in your theme's waveform colours swell and fade with what is playing; the disc goes dark when the deck is empty.
- **Choose how your waveforms look.** Settings ▸ Layout Wizard… lets you pick the deck waveform style:
  **3-BAND** (bass, mids and highs as layers, as before) or the new **RGB** (Rekordbox-style fine stripes, each
  coloured by what is playing at that instant). The decks change as you pick; Esc
  puts them back. Sholto remembers your choice.
- **Try themes on in the Layout Wizard.** The wizard now starts with a theme step: every theme is a small preview card
  (your own themes from the themes folder get their own group). Pick one and the whole app changes to it straight
  away; the waveform step then shows both styles in that theme. Nothing is kept until you press Apply, and Cancel
  or Esc puts back what you had.

- **Set how long and how far a backspin goes.** Settings ▸ Settings… has two Platter feel knobs. Backspin time is how long the platter keeps spinning after you let go (0.6 seconds to start). Backspin distance is how far a firm spin rewinds, in beats (2 to start), and harder spins go a little further. Turn either to 0 and the platter stops dead. Forward flings follow both knobs. Changes apply to the next fling and Sholto remembers them. Your old single release setting is replaced by these two, which start at their defaults.

  ![Settings, Platter feel: the Backspin time and Backspin distance knobs](pictures/settings-platter-feel.webp)


### Improved

- **Choosing your audio output now looks like the rest of Sholto.** The picker opens inside the window in your theme. It says whether this is your first start or your saved device is unplugged, and marks the device in use and the system default. Use ↑↓, Enter and Esc, or click.
- **Track List rows catch a soft sheen of light that follows your pointer.** Nothing moves or resizes; with reduced motion the light just rests on the title.

- **Stem levels now use SHIFT + EQ.** Hold a deck's SHIFT and turn its HI, MID or LOW knob to set that deck's drums, vocals or instrumental level. FX ON/OFF no longer does this, and does nothing in Sholto.
- **Empty deck slots in search are clearer.** A deck with no track now shows as an empty slot, so you can see which deck a load will go to and which is waiting.

- **Loading onto a playing deck now asks for a second press.** The first press shows a warning; press again within 3 seconds to replace the track. This covers the keyboard, the screen and the controller's LOAD buttons, so a stray press can't cut your music.
- **"Birthday Massacre" is now "The Birthday Massacre".** The theme is called by its proper name in the picker, and if you had it selected it stays selected.
- **Song sections now line up with the music's phrases.** Each section on the map shows its length in bars (like DROP 16), builds are no longer mistaken for drops, and loud pop tracks aren't all labelled DROP.
- **Closing the controller guide now shrinks it into its button.** The guide folds into the controller icon in the top bar, which pulses for a moment so you know where to reopen it. If your desktop has animations turned off, it simply fades.

### Fixed

- **The controller-guide hint now stops after its first few showings** instead of coming back every time you launch Sholto.
- **Settings > Output device... no longer marks the speakers in use when master could not be routed there, and picking them again retries.**
- **Key chips are easier to read.** Key chips now have white text and stem chips black text, and a theme can set each one. Dimmu Borgir's key chips are coloured instead of all the same grey.
- **Waveform bands are no longer identical.** Since 1.0 the bass, mid and high bands came out the same, so 3-BAND looked like nested copies and RGB was a single colour. Fixed; each track is re-analysed once the first time you load it.

## v1.0.0

Sholto 1.0 is a rebuild from the inside. The app, the controller and the screen
now talk through one channel instead of three, so at the decks it should feel the
same as before — just steadier. The controller's lights always match what's
actually happening, and a replugged FLX4 comes back the way you left it. It also
means other controllers can be added as nothing more than a new mapping. One
change you'll notice outside the decks: the program is now called `Sholto` — launch
it as `Sholto`, and the installer takes care of the rest.

### New

- **The status light tells you when something's missing.** The little dot in the
  top-right corner turns amber when one of the programs Sholto leans on for
  analysis isn't installed — click it and you get a plain list of what's there,
  what isn't, what you lose without it and the one command to fix it. A
  disconnected controller still wins: the dot stays red and says "Reconnect USB"
  until the unit is back, because that's the one you can fix in seconds.

- **A track that won't load now says so.** If a song can't be decoded when you
  load it onto a deck, a short message at the bottom of the screen names the
  track and the deck; the deck stays usable.

### Improved

- **Replugging the FLX4 puts every light back.** Play, cue, master cue, stems,
  echo and pad mode all light up as you left them the moment the controller
  reconnects, without you pressing anything.

- **Stem and echo pad lights follow the screen.** Change a stem or the echo with
  the mouse and the pad lights on the controller follow, instead of waiting for
  your next press.

- **Themes can colour everything.** Every colour in the app can now come from a
  theme file, down to the stem colours, status dot, tags, controller picture and
  the waveform's vocal lane. Existing themes keep working unchanged — anything a
  theme leaves out falls back to the standard look. `docs/themes.md` lists the
  new optional keys.

### Fixed

- **Waveform bass, mid and high colours now show the real music.** Since 1.0 all three layers were drawn from the same signal, so every track looked alike. Each track re-analyses once the next time you load it.

- **CUE no longer flips its light in the guide.** Pressing CUE while the
  controller guide is open no longer flips the CUE light.

- **Pad mode snaps back after the guide.** If you press a pad-mode button while
  the guide is open, the pad lights go back to the mode you were in when you close it.

- **Search and crate pickers close when you choose.** The search overlay and the
  crate picker now close as soon as you pick a tag or a crate, instead of staying
  open over the library.

- **The audio device picker follows your theme,** instead of staying in the
  default colours.

- **No more purple flash at startup.** The window used to show a purple frame
  before the theme loaded; it now opens in your theme's colours.

- **Key-chip glow on Classic is a touch off-white.**

- **A broken beat tracker no longer earns a "Done" banner.** The installer
  used to warn and carry on if any Python tool failed to install — right for stem
  separation and AI song sections, which are optional, but wrong for the beat
  tracker: without it, no track gets a beatgrid and nothing plays. Now, if the beat
  tracker specifically is broken, the installer says so plainly, tells you nothing
  will play, and exits with an error instead of claiming success. `install.sh`
  still finishes building Sholto first — so you have a binary to retry against —
  but reports failure, not "Done", when it's finished.

- **Analysis that fails now says so.** When one of the background tools dies on a
  track, the library shows an amber **!** where the tick would be instead of leaving
  the row blank — so a track that broke no longer looks like one nobody has got
  round to yet. Hover the **!** and you get the tool's own error, word for word,
  instead of a bare exit code.

- **Stems stop vanishing after a reinstall.** An update to one of the background
  tools Sholto uses for stem separation had quietly broken it: tracks appeared to
  analyse normally but produced no drums, vocals or instrumental. The installer now
  sticks to a set of tool versions that has been tested end to end, and checks the
  separator really produces four stems — with the exact names Sholto looks for — before
  declaring itself done. `./install.sh --verify` re-runs that check any time, names the
  program it actually tested, and says plainly what you lose if one is broken.

- **The installer no longer bails out over an optional tool.** If stem separation or
  AI song sections failed to install, the whole install used to stop dead — even
  before Sholto itself got built — so a machine where one optional tool wouldn't
  build couldn't install Sholto at all. Now a failed optional tool just gets a
  warning and the install carries on; a genuinely required tool failing still warns
  clearly instead of dying with a raw Python error.

- **A re-analysed track that fails no longer keeps its green tick.** If you
  re-analysed a track and the beat detector broke, the track could still show fully
  analysed (green tick) because it remembered BPM and stems from a previous run —
  hiding that the beatgrid you were about to mix on never actually got rebuilt. A
  broken beat detector now shows the failure marker every time, even on a track
  that looks otherwise complete; a failed *optional* step (AI song sections) still
  leaves the tick alone.

## v0.3.0

### New

- **A picture of your controller, with every button explained.** Click the controller
  icon in the top bar and your DDJ-FLX4 appears on screen. Click any knob, pad or button
  to see every way Sholto uses it — including the combinations, like holding Shift. The
  small printed labels on the board answer to a click too, so you can aim at the word
  **SHIFT** rather than the button next to it, which on a small screen is the easier
  target.
- **Press it on the real thing and watch it light up.** With the controller plugged in,
  the guide follows your hands: press a pad and it blinks on screen and tells you what it
  does. **Your decks stay silent while the guide is open**, so you can press PLAY to find
  out what PLAY does without starting the track. Close the guide and everything — including
  the lights on the unit and whatever you had cued — goes back exactly as it was.
- **You can see what Sholto doesn't use.** Controls it acts on are tinted; controls it
  ignores are left plain. No legend to read — TRIM and the FX section simply aren't lit,
  and clicking one says so plainly rather than pretending.
- **One-command install.** `curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash`
  downloads the latest release, installs its tools, and launches it. Re-run to update.
- **F11 toggles fullscreen.**

### Improved

- **Shorter actions menu.** The Enter menu on a track no longer repeats "Load to Deck 1 / 2"
  — **1** and **2** in the track list already do that.
- **Recently used tags come first.** The tag box and the search overlay list the tags you
  picked most recently at the top, so a tagging run stops meaning a lot of typing. The list
  resets when you restart Sholto.

### Fixed

- **Stem levels from the EQ knobs work again.** Hold **FX ON/OFF** and the HI, MID and LOW
  knobs set the drums, vocals and instrumental levels instead of the EQ. The button had been
  listening on the wrong channel, so it had never done anything at all.
- **The BEAT SYNC light comes back on.** The controller's play light had stopped following
  the deck, so a playing deck looked stopped on the unit.
- **The tag box takes the keyboard straight away.** Open the tag editor and type — no click
  needed first.

### Housekeeping

- **Sholto is now under the Business Source License 1.1.** Free for individuals, including
  paid gigs. Organisations need a commercial licence. Every released version becomes
  Apache-2.0 on its change date, so nothing is locked away forever. See
  [LICENSE](LICENSE).
- Added contributing guidelines and third-party notices.
- Rewrote the guide under `docs/` to cover what's on screen. The controller is documented
  in the app itself now, so there is one place to look and it cannot drift out of date.

## v0.2.0

### New
- **Three new themes:** Dimmu Borgir, Aphex Twin, and The Prodigy.
- **M4A / AAC playback.** Tracks in `.m4a` (AAC) now show up in the library and
  play. Decoded through ffmpeg, which Sholto already needs.
- **Shift + CUE restarts the track** from the very beginning on either deck,
  keeping it playing if it was playing.
- **Hot Cue / Pad FX pages.** The HOT CUE and PAD FX1 mode buttons switch each
  deck's pads between hot cues and effects.
- **Beat-synced echo** on PAD FX1 pad 1. Switching it off lets the tail ring out
  (the classic echo-out) instead of cutting dead.
- **Whole-song section map** above each waveform: intro, build, drop, breakdown
  at a glance.
- **Master output to a second sound card** with a MASTER CUE monitor in the
  headphones (Linux / PipeWire).
- **Vinyl platter**: scratch, backspin, brake-to-pause, and Shift + platter fast
  search on the DDJ-FLX4.

### Improved
- **Platter feel.** The platter's touch sensor now drives scratching, so a hand
  resting on the top holds the deck and lifting it releases instantly; no more
  elastic bounce mid-scrub. Releasing after a normal scrub resumes from exactly
  where you let go; only a genuine spin coasts on, and a spinback dies out
  twice as fast.
- **Beatgrid** is a least-squares fit through every detected beat, so the grid
  stays locked across the whole track.
- **Waveform** scaling preserves dynamics between decks; bells are flatter with
  a slower fall-off.
- All platter-feel numbers live in one settings file for easy tuning.
- **Transport is controller-only.** Clicking the section map no longer jumps the track; the platter, CUE, and Shift + CUE are the way to move.
- **Section map is slimmer and follows your theme.** The strip above each
  waveform is about half as tall, and its section colours now come from the
  active theme. Themes can set them explicitly with a `minimap` section, or
  leave it out and get colours derived from their accent, primary, and mint.
- **Waveform follows your theme.** Every theme now colours the waveform's
  bands, grid, playhead, markers, loop band, and gain line in its own
  palette. Themes set them in a `waveform` section; anything left out
  derives from the theme's accent and mint. The inner band stays white on
  every theme so the vocal markers always read.
- **Theme picker shows each theme's colours** next to its name.

### Fixed
- **Side-ring nudges and beat-snap no longer jump the deck** to an earlier
  point after a scratch or when the tempo fader is off centre. The seek was
  reading a stale clock.
- Grid-nudge targeted the wrong deck in some cases.

### Housekeeping
- Licence: dual PolyForm Noncommercial + free individual grant, with a credit
  requirement for published forks. Copyright holder is the project handle.
- `install-deps.sh` for prebuilt-binary users; README offers the prebuilt
  download alongside build-from-source.
- Removed the Drab Majesty, Sub Focus, and Boards of Canada themes.

## v0.1.0

First public build.
