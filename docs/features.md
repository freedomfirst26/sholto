# What Sholto does

The full feature list. For what each part of the screen means, see
[the guide](README.md).

## The tour

- **A tour at first start.** The first time Sholto starts, once your folders and sound output are set, it offers a short tour of the essentials (about five minutes). An amber ring and pointer show each part of the real screen; where a move is safe, you try it and the tour moves on by itself. **Not now** means it is never offered by itself again.
- **F1, Settings ▸ Tour…, or the "?" at the top right** opens the tour's menu at any time. On a card, **Enter** goes on, **Backspace** or the card's **Back** button goes back and **Esc** (or the ×) pauses where you are; F1 brings it back. On a *Your turn* card your keys stay yours, so use the card's **Back** button there. Cards for a part of the screen that isn't showing (an empty deck, a closed search) are passed over, going forward or back.
- **Eleven chapters, replay any of them.** The menu lists every chapter (the screen, your library, search, crates and tags, load and play, the waveform, the tempo tuner, stems, mixing, settings, your controller) with a mark for the essential ones and for which you have done. Resume where you stopped, or play any chapter again. The controller chapter opens the controller guide and lights each real button as you press it.

![The right end of the top bar: the controller guide icon, the record button, the dropout bolt, the controller dot and, last, the "?" that opens the tour](../pictures/tour-help.webp)

![The tour pointing at the Track List's column headings, with its card below explaining how to sort](../pictures/tour-library.webp)

## Your library
- Finds every track in your music folder — **mp3, FLAC, WAV, AIFF, and M4A/AAC** — and reads the artist, title, and other tags automatically.
- Shows everything in a sortable list: **Artist · Track · BPM · Key · Time**.
- Analyses each track once and remembers the result, so it's instant every time after.
- **Your library is backed up before every upgrade** — when a new version of Sholto needs to upgrade your library, it first saves a full copy beside the original (`library.db.bak-…`), keeping the last three.
- **Analyse the Track List in one go** — the waveform-bars button beside Save as crate works out the beats and key of every song in the Track List not analysed yet, a couple at a time in the background. A ring and a count ("12/340") show progress, BPM and key fill in on each row as it finishes, and the same button stops it. It waits while a deck is playing. To analyse your whole library, load the All Tracks crate into the Track List first. Stems are still made when you load a track.

  ![The Track List strip while it analyses: the stop button in its progress ring, and the count](../pictures/tracklist-analyse.webp)
  *Analysing the Track List: the button becomes a stop button with a progress ring.*
- **Choose where the stems go** — Settings ▸ Folders… shows two rows, **Music folder** and **Analysis folder**, each with its own **Change…** button. The stems (about 175 MB per track) go in the analysis folder, so you can put them on a bigger drive; a new install suggests a **Sholto Analysis** folder next to your music. Change it later and Sholto moves the stems already made, with progress, so nothing is analysed again. If a drive isn't connected at start, Sholto asks instead of writing somewhere else.

  ![The Folders panel: the Music folder and Analysis folder rows, each with a Change… button](../pictures/folders-panel.webp)
- **Coming from rekordbox** — export your collection from rekordbox (File ▸ Export Collection in xml format) and pick it in Settings ▸ Import rekordbox library…. Sholto finds those songs in your music folder and brings across their hot cues, memory cues, saved loops, steady beatgrids and star ratings, and turns your playlists into crates. A report shows what came across and lists the songs it couldn't find. Run it again after more prep: nothing is doubled and your changes in Sholto are kept. Songs must already be in your music folder; rekordbox USB sticks and exporting to CDJs aren't supported.

  ![The rekordbox import's report: what came across, and three songs not in the music folder](../pictures/rekordbox-import.webp)

More: [library.md](library.md).

## Finding and organising
- **Search that fits your mix** — press the spacebar and type. Search ranks your tracks by how well they fit the deck you're *not* loading into: the header shows that deck's key, BPM and title. Each track is marked green (a good fit), amber (usable) or grey (a clash) from its key and tempo, with no bar until it is analysed, and half- and double-time count. Tracks you haven't loaded yet come first. With nothing loaded on the other deck (or its key and BPM not known yet), the list is simply A to Z by artist.
  - Type a few letters of a title or artist, or just the initials (`iltwykm` finds "I Like The Way You Kiss Me", `bsn` finds "Born Slippy .NUXX"). Add `bpm:128` (or `bpm:124-128`), `key:8a` or `#vocal` to narrow it down; every word you type has to match. Every rule is in [search.md](search.md).
  - The highlighted or hovered row shows three keys: **↓1** and **↓2** load it onto Deck 1 or Deck 2 (the deck a load goes to is the filled one), and **≡+** adds it to the Track List (**≡✓** once it's in; click it to take it out). The violet list mark at the end of the row does the same, and **Ctrl + L** adds the highlighted song.

    ![The first rows of the search list: the highlighted row shows a Deck 1, a Deck 2 and a Track List key](../pictures/glance-row-actions.webp)
 A side list holds your Track List (pinned at the top, with its song count; click it to search only those songs), your crates and your tags.
  - Search always covers your whole library. To narrow search itself, use a chip (below). It shows the best 250 matches.
- **Narrow search to a crate or tag** — click a crate or tag in the side list (or press **Enter** on it) and it becomes a chip in the search box; the list narrows to it, still ranked by fit. A click replaces: clicking another crate or tag swaps the chip, and clicking the one in use takes it off. The side list marks the one in use and shows how many tracks each would leave, and typed words filter on top. Click a chip's **×**, or press **Backspace** in an empty box, to take it off; the **×** at the right end of the box clears the typed text and every chip at once. Chips only narrow search; they don't filter the main list. If a re-rank takes a moment, the old list dims and a light runs down the fit bars; with reduced motion it just dims.

  ![The search box holding a crate chip and a tag chip, with those two marked in the side list](../pictures/glance-chips.webp)

- **Load straight from search** — **Enter** loads onto the deck shown, **← / →** switches deck, and **Shift + 1** / **Shift + 2** load onto Deck 1 / Deck 2 directly.
- **The Track List** — the main view's list. **Ctrl + L** in search, the **≡+** key on a song's row, or the list-plus that shows on a crate or tag when you hover it, adds that song, crate or tag to it and leaves search open so you can add more; the Track List at the top of the side list washes violet and shows **+** and how many songs landed. Once it's in, the key shows a tick; click it again to take it back out. Loads add and never replace, and a song is never listed twice. The strip above the list shows what you've loaded; **×** removes the songs that source brought in, and **Save as crate** copies the whole list, in order, into a new crate named for today's date (you can change the name first; the list stays as it is). Click a column heading (Artist, Track, Genre, BPM, Key, Time, Rating) to sort the list by it, and again to flip the direction; the choice is kept when you restart. Drag the grip to reorder (that returns the list to your own order), press **Delete** to remove the highlighted song, or press **Ctrl + Del** twice in search to clear it. It is kept when you restart Sholto, and holds **All Tracks** on first launch. When it is empty it shows ghost rows (an add row above two faded rows) and says how to fill it.

  ![The empty Track List: an outlined add row above two faded rows, and the line saying to click the add row to open search, then click the list button on a song](../pictures/tracklist-empty.webp)
- **See both decks while you search** — the two deck slots in the header each show a spinning platter (one turn per bar, stopped if your desktop asks for reduced motion) with a ring of the time left (red in the last 45 seconds), the title, key, BPM and time left. Click a slot to load the highlighted song onto it. An empty slot is dark and faint; a loaded one is filled in its deck colour and shows a play or pause mark with its time (green while it plays). The deck a load goes to has a bright edge and a notch on top, and if it is empty it says "empty · loads here" with a down arrow; the platter reads **⇧1** / **⇧2**, the key that loads there; if it is playing the slot turns amber, and after the first press it turns red and reads "again to replace".

  ![The deck slots in the search header: one deck playing with the other left as an empty slot and chosen as the target, then that deck loaded and paused](../pictures/glance-slots.webp)
- **Asks before replacing a playing deck** — loading onto a deck that is playing shows "Press again to confirm load"; load again within 3 seconds to confirm. This applies to the keyboard, the screen and the controller's LOAD buttons.
- **Undo a load** — **Ctrl + Z** within 10 seconds of a load puts the previous track back on that deck, paused at the spot where you replaced it. (EQ, filter and loop settings are not restored.)
- **Star ratings** — each song can have 0 to 5 stars, shown in a Rating column in both the Track List and the search results. Click a star to rate an unrated song. On a song that already has a rating, the first click only previews the new rating (outlined in the accent colour, with "Click again to change rating to N★" on hover) and a second click on the same star within 3 seconds keeps it; Esc, a click anywhere else, scrolling the list or waiting 3 seconds puts the old rating back, so a stray click never changes a rating. Clearing a rating works the same way: click its current star twice. Or press **Alt + 0** to **Alt + 5** on the highlighted song (in the Track List or in search; 0 clears). A song's actions menu has **Rate…**, then press 0 to 5. Click the RATING heading to sort by it (unrated songs go last). Ratings live in Sholto's library and are never written to your music files; when a file already carries a rating (an MP3's popularity tag) Sholto takes it on the next scan, but only for songs you haven't rated.

  ![A rated song armed for a change: its stars outlined in the accent until the second click](../pictures/rating-confirm.webp)

- **Genres from your files** — Sholto reads each song's genre tag when it scans, so search finds songs by genre, shows it in its own column in the results (click a column heading, Artist, Track, Genre, BPM, Key or Time, to sort them, and again to flip; a new search goes back to best match first), and lists your genres (with counts) under TAGS in the side list. Click one to narrow search to it, or hover it and add all its songs to the Track List. Genres come from the files and can't be edited in Sholto.
- **Tags** — label any track with words that matter to you ("peak time", "vocal", "drum & bass"), then filter the whole library down to a tag in one click.
- **Crates** — group tracks into crates (like playlists or record boxes) and jump to a crate's contents instantly. An **All Tracks** crate always holds everything; **Ctrl + L** in search adds a crate's songs to the Track List.

## Reading your tracks
- **Automatic beat and tempo detection** — Sholto finds the BPM and marks the downbeats so your beatgrid lines up.
- **Key detection** — every track gets its musical key (with the Camelot code) so you can mix in harmony.
- **Beats found inside Sholto** — no extra program to install: the beat and bar finder (the Beat This! model, MIT-licensed) is built in.
- **Stem separation** — splits a track into its parts (vocals, drums, bass, and the rest) so you can drop out the vocal or bring back the beat, live. It is built in: the first time, Sholto downloads Meta's separation weights (84 MB); on a PC with an NVIDIA card and the optional GPU pack it takes seconds, otherwise a minute or two. Control the stems two ways: press the **SAMPLER** pads to switch each stem on and off (or solo one), or hold **SHIFT** and turn the EQ knobs to fade them. A stem you mute or turn all the way down greys its band in the disc's glow (drums the bass, instrumental the mid, vocals the high), so you can see at a glance what's out. With every stem up the deck plays the original track exactly, not the separation's rebuild of it; whatever the separation could not place rides along with the instrumental stem.
- A small progress bar shows a track being analysed, and a check mark when it's ready.
- **A system report when something is missing** — if a helper Sholto uses for beats, stems or M4A/AAC playback isn't installed, a small amber dot appears at the top right. Click it for a report: a headline says at a glance whether everything is fine, and each feature shows an icon and **Ready**, **Fallback** or **Not available**. Each fix comes with the exact command and a **Copy** button; restart Sholto after installing.

  ![The system report: an amber "Running with gaps" headline, beats, BPM and key ready, stem separation not available with "To fix: run this in the Sholto folder." and ./sholto-setup, and M4A / AAC playback ready](../pictures/system-report.webp)

## Playing and mixing
- **Two decks** you can play, scrub, and mix independently.
- **3-band EQ** on each deck (highs, mids, lows) — cut a band all the way to silence, like a hardware isolator. With all three knobs back at the centre it leaves the sound untouched, and on the DDJ-FLX4 the EQ and TRIM knobs' centre click lands exactly there.
- **Auto gain** — every track plays at the same loudness, so you no longer ride TRIM on each new track. Sholto measures how loud each track really is (in LUFS, the way radio and streaming do) while it analyses it, and turns a loud master down or a quiet one up to match. TRIM still works on top. Hover a deck's title to see how much it is turned up or down (a chip beside the key shows it all the time if you tick **Settings ▸ Show auto gain on the decks**; hidden by default); switch auto gain off with **Settings ▸ Auto gain**. More: [deck.md](deck.md#auto-gain).
- **Filter knob** per deck — sweep from a low-pass to a high-pass for that classic build-up-and-drop feel.
- **Headphone cue** — pre-listen a track in your headphones while the crowd still hears the other deck.
- **Headroom and a limiter, no clipping** — a track at the TRIM centre plays 6 dB below full scale, on master and in your headphones, leaving room for EQ boosts and a two-deck blend. Above that, a transparent limiter on each output holds the peaks just under full scale, so pushing TRIM and EQ up never makes the sound crackle at the speakers.
- **Beat loops** — set a loop on the beat and halve or double its length on the fly.
- **Manual loops** — press **LOOP IN** where the loop should start and **LOOP OUT** where it should end (keys **I** and **O**); both snap to the nearest beat, and a loop ended just behind the playhead still loops straight away. While it loops, IN or OUT moves that end to where you are. **SHIFT + IN** or **SHIFT + OUT** (IN ADJUST / OUT ADJUST) lets the jog wheel slide that end by hand, a hair at a time, with its button blinking; press the same again to finish. **SHIFT + 4 BEAT/EXIT** (RELOOP, key **L**) brings back the last loop you used on this track, or jumps to the start of the one running. Loops need the track's stems, like beat loops.
- **Memory cues** — as many cue points per track as you like, each in one of eight colours and with an optional name. **SHIFT + CUE/LOOP CALL ▶** (MEMORY, key **M**) saves one at the playhead, snapped to the beat. With no loop running, **CUE/LOOP CALL ◀ / ▶** (keys **[** / **]**) jump to the previous / next memory cue or saved loop; a playing deck keeps playing and a paused one stays paused, so CUE then sets the cue point there. **SHIFT + CUE/LOOP CALL ◀** (DELETE, **Backspace**) deletes the running saved loop, else the point you last jumped to, else the one under the playhead. Markers you dropped with **M** before now show as red memory cues.
- **Saved loops** — press MEMORY while a loop is running and it is saved with the track, in the same list as your memory cues (pressing it twice on the same loop saves it once). Calling a saved loop jumps to its start and switches it on. Star one saved loop per track as the **active loop** and it switches on by itself when the track plays into it.
- **The memory panel** — the memory chip under the waveform (a pin and the number of memory cues, a loop and the number of saved loops) opens a list over the disc: one row per point with its colour, bar and beat, name and loop length. Click a row to jump to it, double-click the name to rename it, click the colour dot for eight colours, click the star to make a loop the active one, × to delete; Esc or a click outside closes it. On the waveform and the overview, click a flag or a loop bar to jump there, drag it to move it, drag the edges of a running loop to resize it, and right-click a flag for Rename, Colour, Active loop and Delete.

  ![Deck 1 with three memory cues (one named "Vocal in"), two saved loops (the starred one active), two numbered hot cues and a running loop, with the memory panel open over the disc](../pictures/memory-cues.webp)
- **Cues follow the beatgrid** — when you nudge the grid or change the BPM to fix it, memory cues, saved loops, hot cues and the cue point move with the beat each one sits on, so they stay on the kick you set them on. Loading or re-analysing a track never moves them.
- **Studio-quality pitch** — a deck sped up or slowed down with the tempo fader, sync, a scratch or a backspin keeps its hi-hats and cymbals as bright as at the track's own speed, and a fast spin doesn't add whistles or grit.
- **Key lock** — with Key lock on, the tempo fader, BEAT SYNC and Magnalock change a track's speed but not its key, so a vocal sped up 8 % still sounds like the singer. It is on for both decks from the start and Sholto remembers it per deck. Click the padlock beside the key chip (closed and coloured while on), press **K** / **Shift + K**, or on the FLX4 hold **SHIFT** and press **SAMPLER**, then pad 1. Scratches, backspins and the brake still sound like vinyl, and at the track's own speed the sound is exactly as without it. More: [deck.md](deck.md#key-lock).
- **Magnalock** (magnetic beat-snap) — when both decks are playing and the beats drift close together, the jog wheel gently "holds" on the beat and both waveforms glow green; let go and the deck locks to the other one's grid. No button to arm — it just happens. More: [deck.md](deck.md#magnalock).
- **Phrase-queued start** — with one deck playing, press **SHIFT + PLAY** on the paused deck (or **T** for Deck 1, **Shift + T** for Deck 2) and it comes in exactly on the playing deck's next phrase line, at the same tempo and on the right bar. It starts silently two bars early so it is already in time, then opens up on the line at your own fader. A small clock between the decks counts down the bars (the last bar in beats), and a line marks the moment on both waveforms and overviews; until then the paused deck's waveform scrolls along to show what will come in. Press the same keys again to cancel. A press in the last bar before a phrase line goes to the line after, so it never lands late.
- **Phase meter** — a strip between the decks with a gauge of how far apart their beats are, in milliseconds, so you can see whether two tracks are really in time. When the two decks are on different beats of the bar (their bars don't line up), a beat counter appears either side in the warning colour; once the bars line up again they go. The chain icon beside it closes on a green disc when the decks are locked. More: [deck.md](deck.md#phase-meter).
- Pick which speakers or headphones Sholto plays to (it asks on first start, or **Settings ▸ Output device…**), and it remembers your choice. Your connected controller is listed first, as "Controller (<card name>)", so you can send the master mix back to it after picking speakers.
- Sholto shows its icon in the system tray; click it to bring the window back.
- **Resources dot** — next to the setup dot at the top right, a chip icon and dot show how hard your computer is working. Green is fine; amber when the CPU has been above 70% for a few seconds or free memory is under 20%; red above 90% or under 10%. Hover it for the numbers. Click it to open the system report, which also shows CPU and memory and, on a PC with an NVIDIA card, the card's name, how busy it is, its video memory and whether stems run on the GPU or the CPU. It also shows how close the audio came to dropping out since the sound card opened: how long the audio took to fill each buffer (typical, 99th percentile and worst) against the 20 ms it has, how many buffers took longer, and how often the audio woke up late. Close and reopen the report to refresh the numbers. On Linux and Windows.
- **Dropout light** — beside the resources dot, a small bolt that is grey while the sound is clean and flashes red whenever the audio tears (a crackle or dropout). A number beside it counts the tears in the last minute, and hover gives the time of the last one. On Linux it also reads PipeWire's missed-cycle counter, which catches dropouts Sholto itself cannot see.
- **Record your mix** — click the round record button at the top right, left of the controller dot, and Sholto records everything you play to a WAV file, named by the date and time. The dot turns red and the time recorded so far counts up beside it; click again to stop, and a message shows the full path of the saved file (or says what went wrong). Click the message to open its folder in your file manager.

  ![The top bar while recording: the red record dot and 1:02:03 recorded, left of the controller dot and the tour's "?"](../pictures/record-mix.webp)

  ![The message when a recording stops: the saved file's full path and "Click to open the folder"](../pictures/mix-saved-toast.webp)
- **Where your recordings go** — by default, your computer's Music folder (`~/Music` on Linux, `Music` in your user folder on Windows), not your library folder. To change it, open **Settings ▸ Folders…**: under the Music and Analysis folders, the **Recording folder** card shows the folder's full path, **Change…** picks another, **Open folder** opens it in your file manager and **Use default** goes back to the Music folder. Sholto remembers your choice and makes the folder if it isn't there. If the chosen folder can't be written to (say a USB drive that isn't plugged in), that recording goes to the Music folder instead and a message tells you so.

  ![Settings ▸ Folders…, Recording folder card: the folder's full path with Change…, Open folder and Use default](../pictures/folders-panel.webp)

More: [deck.md](deck.md).

## Seeing your tracks
- **Waveforms coloured by frequency** — deep bass, mids, and highs each get their own colour, and the height shows how intense each moment is, so you can spot the intro, the build-up, the drop, and the breakdown at a glance.
- **Two waveform styles**, chosen in **Settings ▸ Layout Wizard…**: **3-BAND** (the default: Rekordbox's 3Band look, bass blue, mids amber, highs white) or **RGB** (Rekordbox-style, coming later: greyed out for now). See [waveforms.md](waveforms.md).
- **Beat-grid markers** along the top, with the downbeats highlighted.
- **Your cues on the waveform** — a memory cue is a line with a flag in its colour (and its name beside the flag), a saved loop a bar along the top (filled with a star when it is the active loop), a hot cue a line with its pad number in its colour, and a pending LOOP IN a dashed line. On the overview, memory cues are small triangles along the top edge, saved loops and hot cues sit along the bottom.
- **A spinning vinyl disc** per deck that turns in time with the track, its ring shading from green to red as the track plays out and flashing near the end. Behind the BPM in the middle, soft bass, mid and high glows in your theme's waveform colours swell and fade with the music.
- **Vocal clash warning** — when both decks' vocals will sing over each other, the stretch is hatched in red on both waveforms and a badge between the decks counts the bars down to it ("VOCAL CLASH IN 8 BARS"), turning red in the last 4 bars; while it happens the badge reads "VOCALS CLASHING" and a red frame pulses round the waveforms. It only counts when you can hear both decks singing: with either deck's vocals pad off, its vocals turned right down with SHIFT + HI, or its channel fader down, there is no clash and the warning clears at once; it comes back when the vocals do. To fix one, drop a vocal (SAMPLER pad or SHIFT + HI) or move the mix. A deck whose stems aren't ready shows a grey "no vocal map" chip. Needs the stem analysis to have finished on both tracks. More: [deck.md](deck.md#vocal-clash).
- **Vocal bars** — the green bars on the waveform show where the vocals sing; they only mark sung parts, not hi-hats or synth stabs that leaked into the vocal stem. If one is still wrong, right-click it and choose **Not vocals** (saved for that track, and the clash warning stops counting it); right-click the waveform and choose **Restore detected vocals** to undo your erasing.
- **Stem chips** under each disc (vocals / instrumental / drums) — lit when you can hear that part, hollow when it's muted.
- The deck dims red when its volume is all the way down.
- **Eleven colour themes**, plus your own. The Layout Wizard's first step lets you try every theme on the whole app before you apply it; **Settings → Theme** switches straight away. See [themes.md](themes.md).

## Your DDJ-FLX4

Plug it in and it works. Click the controller icon in the top bar for a picture of
your DDJ-FLX4 with every knob, pad and button explained, including the Shift
combinations. Press anything on the real controller and the guide lights up the
matching control, without touching your decks. Controls Sholto doesn't use are
left uncoloured, so you can see at a glance what's live.

Close the guide (Esc, or its × button) and it shrinks into the controller icon, which pulses so you know where to reopen it; with your desktop's animations off it just fades.

**The CUE button.** The big CUE next to PLAY works like Rekordbox. Paused away from the deck's cue point, press it to set the cue point right there (snapped to the nearest beat). Paused on the cue point, hold it to play from there; let go and the deck jumps back and pauses (press **PLAY** while holding to keep playing). While playing, press it to jump back to the cue point and pause. Until you set one, the cue point is the track's first downbeat. It is saved with the track, shows as an orange marker on the waveform and the overview, and the button blinks when the deck is paused away from the cue point and lights when it is on it. **SHIFT** + CUE still restarts the track from the beginning. The HOT CUE pads are separate and untouched.

**SHIFT + PLAY.** On the paused deck, while the other deck plays, it queues that deck to start on the playing deck's next phrase, in time (the countdown shows between the decks and on both waveforms, and the PLAY button blinks). Press it again to cancel.

**The loop section.** **IN** sets a loop's start and **OUT** its end, and the loop starts at once; while a loop is running, IN and OUT move that end to where you are. **SHIFT + IN** and **SHIFT + OUT** (IN ADJUST and OUT ADJUST) let the jog wheel move that end by hand, with its button blinking; press the same again, the other one, or end the loop to stop. **4 BEAT/EXIT** still starts a four-bar loop or exits the running one; **SHIFT + 4 BEAT/EXIT** is RELOOP, which brings back your last loop. **CUE/LOOP CALL ◀ / ▶** halve and double a running loop and otherwise jump to the previous and next memory cue or saved loop; **SHIFT + ▶** is MEMORY (save the running loop, or a memory cue at the playhead) and **SHIFT + ◀** is DELETE.

**The pad pages.** The HOT CUE, PAD FX1, BEAT JUMP and SAMPLER buttons switch a deck's eight pads between four jobs. Hold **SHIFT** while you press one of those buttons to reach its second page: BEAT LOOP behind BEAT JUMP, KEY SHIFT behind SAMPLER, and two pages Sholto leaves dark. The pads on the real controller are simply lit or unlit; any colours show on screen only.

- **HOT CUE** saves up to eight cue points per track. Press an empty pad to save a cue at the playhead (snapped to the nearest beat); the pad stays lit while it holds a cue. Press a saved pad to jump to it: a playing deck keeps playing, and a paused deck plays only while you hold the pad (a preview), then comes back to the cue when you let go. Press **PLAY** while you hold the pad and the deck keeps playing after you let go. **SHIFT** + pad deletes that pad's cue. Cues are saved with the track and come back when you load it.
- **PAD FX1** — hold pad 1 to echo the deck in time with the beat (lit while the echo is on); let go and the echo tail rings out. Hold pad 2 to crush the deck into gritty lo-fi, like the CRUSH effect on Pioneer gear: it lowers the bit depth and the sample rate together (about 5 bits and an eighth of the sample rate, clearly audible on any track); let go and the track comes back clean. Hold pad 3 to roll a short slice of the beat over and over; let go and the track carries on where it would have been. Hold pad 4 for **Trans**, a beat gate: the deck is chopped on and off in time with the beat grid for as long as you hold it, then plays on unbroken (a small icon shows on the deck while it is on). Hold pad 5 for **Reverb** (a big room around the music; let go and the tail rings out), pad 6 for **Flanger** (a jet-plane whoosh) or pad 7 for **Filter** (the highs swept away and back again); let go of the flanger or filter and the sound eases back to normal. Pad 8 does nothing, and **SHIFT** does nothing here.
- **BEAT JUMP** — the eight pads move the playhead in back and forward pairs: 4 bars back (pad 1) and forward (pad 2), 8 bars back (pad 3) and forward (pad 4), 16 bars back (pad 5) and forward (pad 6), 32 bars back (pad 7) and forward (pad 8), counted in beats of the track's own tempo (a bar is 4 beats, so 32 bars is 128 beats); a jump past the start or end of the track stops there; all eight stay lit. **SHIFT** + pad 7 halves how far every pad jumps and **SHIFT** + pad 8 doubles it, from an eighth up to eight times the printed jumps (so pad 8 can jump anything from 4 to 256 bars, and pad 2 from half a bar to 32 bars); the size goes back to normal each time Sholto starts. **SHIFT** + the other pads does nothing.
- **SAMPLER** — pads 1–3 mute and bring back the vocals, instrumental and drums stems (lit while you can hear that part); pads 5–7 solo them (lit while that part is the only one you hear), and pressing the soloed pad again brings all three back. Pads 4 and 8 do nothing, and **SHIFT** does nothing here. The stems need the track's stem analysis to have finished.
- **BEAT LOOP** (**SHIFT** + **BEAT JUMP**) — the eight pads start a loop of 1/4, 1/2, 1, 2, 4, 8, 16 or 32 beats, snapped to the beat; while a loop is running, a pad of another length changes the loop to that length from the same start, and the pad of the loop's own length ends it. All eight stay lit.
- **KEY SHIFT** (**SHIFT** + **SAMPLER**) — pad 1 turns Key lock on or off for that deck and is lit while Key lock is on. Pads 2–8 stay dark and do nothing.
- **KEYBOARD** (**SHIFT** + **HOT CUE**) and **PAD FX2** (**SHIFT** + **PAD FX1**) are dark: Sholto gives their pads no job yet, so pressing them does nothing.

**BEAT FX.** The BEAT FX section is one effect unit for either deck or both: **FX SELECT** picks Echo, Reverb, Flanger or Filter (**SHIFT + FX SELECT** goes back the other way), **LEVEL/DEPTH** sets how much of it you hear, **CH SELECT** puts it on deck 1, deck 2 or both, and **FX ON/OFF** switches it on (the button lights while it is on). Switch it off and echoes and reverbs ring out instead of stopping dead. All four follow the tempo: **BEAT ◀ / ▶** set the echo's repeat time, the reverb's length, or how long one flanger whoosh or filter sweep takes. More in [the deck page](deck.md#beat-fx).

**The BEAT ◀ / ▶ buttons.** ◀ halves and ▶ doubles the length of whichever effect you touched last. Touch anything in the BEAT FX section and they change the Beat FX: Echo from 1/8 to 4 beats, Reverb from 1 to 16, Flanger and Filter from 1 to 32. Hold a pad effect on the PAD FX1 page and they change that instead, on the deck you held it on: Roll from 1/16 and Echo from 1/8 up to 4 beats, Trans from 1/16 up to 1 beat, Reverb from 1 to 16 beats, and Flanger and Filter from 1 to 32 beats; the pad effect and its length show next to the effect icons on the deck, for example "Roll 1/4" or "Reverb 4 beats". Hold **SHIFT** and press them to nudge that deck's beat grid one beat earlier or later instead.

**Headphones MIX.** Turn it fully to CUE and your headphones carry only the deck(s) you cued; fully to MASTER, only what the crowd hears; anywhere in between, a blend of the two. Until you first turn it after starting Sholto, the headphones carry the cue only. With **MASTER CUE** on, the master counts as cued, so you hear it at the CUE end too. HEADPHONES LEVEL, MASTER LEVEL and MIC LEVEL are analogue knobs on the controller itself.

**Browsing with the controller.** Turning the browse knob scrolls the Track List, and **LOAD 1** / **LOAD 2** loads the highlighted track (or the search pick while search is open). If the deck is playing, press **LOAD** a second time within 3 seconds to replace it. Hold the knob for about a second to re-analyse the highlighted track.

![The controller guide — the DDJ-FLX4 drawn on screen with the jog wheel selected, and a panel explaining every way of using it](../pictures/sholto-faceplate.webp)

**The jog wheel is 1:1.** One turn of the platter is one turn of a 33⅓ rpm record (1.8 seconds of music), with no boost: spin it back and the music rewinds exactly as far as your hand did, and when you let go the deck simply carries on playing from where it is. The old Backspin time and Backspin distance knobs in **Settings ▸ Settings…** no longer do anything.

Adding support for another controller is straightforward — Sholto keeps each
device's button layout in one place.

## Keyboard

- **Search is mouse-only by default.** Its keyboard shortcuts (everything marked "in search" below, plus ↑ / ↓) are off; typing, **Esc** and **Space** still work. Set `GlanceOptions.KeyboardShortcutsEnabled` to turn them on.
- **Space** — open search (ranks tracks by fit against the deck you're not loading into; type to narrow, or search crates and tags).
- **Shift + 1 / Shift + 2** (in search) — load the highlighted track straight onto Deck 1 / Deck 2.
- **← / →** (in search) — choose which deck **Enter** loads onto.
- **Tab** (in search) — switch between the track list and the side list (crates, tags).
- **Enter** (in search, on a crate or tag) — add or remove it as a chip. **Ctrl + L** adds the highlighted song, crate or tag to the Track List. **Ctrl + Del** twice clears it. **Backspace** in an empty search box removes the newest chip.
- **Ctrl + Z** — undo the last load (within 10 seconds).
- **↑ / ↓** — move up and down the track list.
- **1 / 2** — load the highlighted track onto Deck 1 or Deck 2.
- **Enter** — open the actions menu for the highlighted track (add it to a crate, or tag it).
- **P** — play / pause Deck 1; hold **Shift** for Deck 2.
- **T** — bring Deck 1 in on the playing deck's next phrase; hold **Shift** for Deck 2. Press again to cancel.
- **G** — open the beatgrid / tempo tuner on the playing deck; then **↑ / ↓** change the tempo and **← / →** nudge the grid.
- **M** — MEMORY on Deck 1: save the running loop, or a memory cue at the playhead; hold **Shift** for Deck 2.
- **I / O** — LOOP IN / LOOP OUT on Deck 1; hold **Shift** for Deck 2.
- **L** — RELOOP on Deck 1: bring back the last loop; hold **Shift** for Deck 2.
- **[ / ]** — CUE/LOOP CALL ◀ / ▶ on Deck 1: halve / double a running loop, otherwise jump to the previous / next memory cue or saved loop; hold **Shift** for Deck 2.
- **Backspace** — DELETE on Deck 1: delete the running saved loop or the memory cue you are on; hold **Shift** for Deck 2.
- **K** — turn Key lock on or off for Deck 1; hold **Shift** for Deck 2.
- **C** — send Deck 1 to your headphones (cue), or take it off again; hold **Shift** for Deck 2. Same as the controller's headphone buttons.
- **F** — switch Beat FX on or off; **E / R** pick the previous / next effect; **, / .** halve / double its length (like BEAT ◀ / ▶, they follow whichever effect you touched last); **- / =** turn its level down / up; **V** moves it on to deck 1, deck 2 or both.
- **Esc** — close the tuner.
- **F11** — toggle fullscreen.
- **F1** — open the tour's menu, or pause the tour while it plays.

The full table, with the Shift variants, is in [the guide](README.md#keyboard-at-a-glance).
