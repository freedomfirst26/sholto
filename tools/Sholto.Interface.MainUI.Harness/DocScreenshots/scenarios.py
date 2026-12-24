"""Writes the harness scenarios behind the README/docs screenshots.

Usage: scenarios.py WORKDIR [HERO_THEME]. Expects WORKDIR/library (made by capture.sh); writes
WORKDIR/sc/*.json, whose screenshots land in WORKDIR/raw/.
The decks get a made-up analysis ("analyse" steps) because the harness runs no analysers."""
import json, sys, os
HERE=os.path.dirname(os.path.abspath(__file__))
S=os.path.abspath(sys.argv[1])
LIB=f"{S}/library"
rows=[l.rstrip('\n').split('\t') for l in open(f"{HERE}/tracks.tsv")]
THEMES=["Classic","Serato","Front Line Assembly","Silence Groove","Jeremy Soule","Type O Negative",
        "The Birthday Massacre","Pantera","Dimmu Borgir","Aphex Twin","The Prodigy"]
# The last click leaves a row highlighted that no deck holds. It must be one the list shows at 1200x900: a click on a row out
# of view stops the scenario before its screenshots.
def base(x_sec=140, y_sec=50, theme=None, lufs=(None, None)):
    a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]
    if theme: a+=apply_theme(theme)
    for ar,t,d,b,k in rows:
        a.append({"action":"row","track":f"{LIB}/{ar} - {t}.mp3","bpm":float(b),"camelot":k})
    a+=[{"action":"click","target":"TrackList","index":3},{"action":"key","key":"D1"},
        dict({"action":"analyse","deck":1,"seconds":360,"camelot":"8A"},**({"lufs":lufs[0]} if lufs[0] is not None else {})),{"action":"play","deck":1},
        {"action":"wait","seconds":x_sec},
        {"action":"click","target":"TrackList","index":5},{"action":"key","key":"D2"},
        dict({"action":"analyse","deck":2,"seconds":360,"camelot":"9A"},**({"lufs":lufs[1]} if lufs[1] is not None else {})),{"action":"play","deck":2},
        {"action":"wait","seconds":y_sec},
        {"action":"click","target":"TrackList","index":4}]
    return a
def pick_theme(name):
    i=THEMES.index(name)
    return [{"action":"key","key":"Home"}]+[{"action":"key","key":"Right"}]*i
def apply_theme(name, rgb=False):
    a=[{"action":"click","target":"LayoutWizard"}]+pick_theme(name)+[{"action":"key","key":"Enter"}]
    a+=[{"action":"key","key":"D1" if rgb else "D2"},{"action":"key","key":"Enter"}]
    return a
def shot(out, scale=2): return {"action":"screenshot","out":f"{S}/raw/{out}.png","scale":scale}
def write(name, actions):
    os.makedirs(f"{S}/raw",exist_ok=True)
    json.dump({"actions":actions},open(f"{S}/sc/{name}.json","w"),indent=1)
os.makedirs(f"{S}/sc",exist_ok=True)
hero=sys.argv[2] if len(sys.argv)>2 else "The Birthday Massacre"
# hero + style closeups
a=base()
for t in ["The Birthday Massacre",hero]: a+=apply_theme(t)+[shot(f"main-{t.replace(' ','_')}")]  # compose.py's hero is always the first
a+=apply_theme(hero, rgb=True)+[shot("main-rgb",3)]
a+=apply_theme(hero, rgb=False)+[shot("main-3band",3)]
write("main",a)
# empty Track List: the theme on, no scan, so the list stays empty
write("tracklist-empty",[{"action":"controller","on":True}]+apply_theme(hero)+[shot("tracklist-empty")])
# wizard
# Apply the theme first: the waveform step's legend swatches are built when the wizard opens, from the
# theme worn then, and do not follow a try-on.
# The theme step is shot while trying the theme on (the CURRENT tag then sits on the short
# "Silence Groove" card instead of truncating the long name); Esc puts it back.
a=base()+[{"action":"click","target":"LayoutWizard"}]+pick_theme(hero)+[shot("wiz-theme"),{"action":"key","key":"Escape"}]
a+=apply_theme(hero)+[{"action":"click","target":"LayoutWizard"}]
a+=[{"action":"key","key":"Enter"},{"action":"wait","seconds":3},shot("wiz-wave")]
write("wizard",a)
# Theme montage: the same moment in every theme, so only the colours differ. Deck 1 is paused (P) and its key has settled
# before the first shot. The window is 1060 wide, so the GENRE gap closes up and one crop holds title, BPM and key. All
# eleven are taken, so the choice in compose.py can be made (and changed) by looking at them.
a=base(x_sec=20, y_sec=5)+[{"action":"key","key":"P"},{"action":"click","target":"WindowSize:1060x900"},{"action":"wait","seconds":5}]
for t in THEMES: a+=apply_theme(t)+[shot(f"theme-{t.replace(' ','_')}")]
write("themes",a)
# try-on animation frames, 2x, cropped by compose.py
a=base(x_sec=20, y_sec=5)+[{"action":"click","target":"LayoutWizard"},{"action":"key","key":"Home"}]
for i in range(len(THEMES)):
    a+=[shot(f"tryon-{i:02d}"),{"action":"key","key":"Right"}]
write("tryon",a)
# Magnalock's switch: the same pair with the chain between the decks ready (open), then clicked off (slashed). 2x, cropped by compose.py to the strip between the decks.
a=base(x_sec=1.875*40+0.15, y_sec=70, theme=hero)+[shot("magnalock-on"),{"action":"click","target":"Magnalock"},{"action":"wait","seconds":0.6},shot("magnalock-off")]
write("magnalock",a)
# Key lock: both decks loaded with a key; K turns deck 1's Key lock off (it starts on), deck 2 keeps it on. 2x,
# cropped by compose.py to the two key chips and their locks.
a=base(theme=hero)+[{"action":"key","key":"K"},{"action":"wait","seconds":0.6},shot("key-lock")]
write("key-lock",a)
# Stem down greys its band on the disc: deck 1 SHIFT + LOW turned to silence (drums: the bass glow), deck 2's vocals
# muted from the SAMPLER pad (the high glow). One shot before, one after, then the drums back up.
a=base(theme=hero)+[{"action":"wait","seconds":0.6},shot("stem-bands-up")]
a+=[{"action":"gesture","event":"DeckShift","deck":1,"on":True},{"action":"gesture","event":"EqMoved","deck":1,"band":"Low","value":0.0},
    {"action":"gesture","event":"DeckShift","deck":1,"on":False},{"action":"gesture","event":"StemToggle","deck":2,"group":1},
    {"action":"wait","seconds":0.6},shot("stem-bands-down")]
a+=[{"action":"gesture","event":"DeckShift","deck":1,"on":True},{"action":"gesture","event":"EqMoved","deck":1,"band":"Low","value":0.5},
    {"action":"gesture","event":"DeckShift","deck":1,"on":False},{"action":"wait","seconds":0.6},shot("stem-bands-back")]
write("stem-bands",a)
# Stems being made: deck 1's status chip under the disc at its widest (100%) and at 40%, then the window at 1060 and 800 wide to
# check that nothing is cut or pushed aside. 2x; compose.py crops the 40% shot.
def stems_making(percent): return {"action":"analyse","deck":1,"seconds":360,"camelot":"8A","stemsPercent":percent}
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
a+=[{"action":"click","target":"TrackList","index":3},{"action":"key","key":"D1"},stems_making(100),{"action":"play","deck":1},
    {"action":"wait","seconds":140},shot("stems-making-100"),stems_making(40),{"action":"wait","seconds":0.6},shot("stems-making")]
a+=[{"action":"click","target":"WindowSize:1060x900"},{"action":"wait","seconds":0.6},shot("stems-making-1060")]
a+=[{"action":"click","target":"WindowSize:800x600"},{"action":"wait","seconds":0.6},shot("stems-making-800")]
write("stems-making",a)
# Vocal clash: both decks analysed with a made-up vocal map ("vocals": 24 s sung from 20 s, every 40 s), both playing.
# Deck 1 plays 120 s, then deck 2 starts: deck 2's next vocal (60 s) is 15 s = 8 bars away at 128 BPM, exactly when deck 1's
# (180 s) starts, so the badge counts down from 8 bars. 13 s later the clash is 1 bar away and its red hatching is on both
# waveforms; 3 s after that they sing over each other and the frame pulses. Last, deck 2 reloaded with no vocal map: the
# grey "NO VOCAL MAP" chip. The badge pulses, so the clash ahead is shot four times and compose.py keeps the brightest. 2x, cropped by compose.py.
def clash_decks(vocals2=True):
    a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
    for ar,t,d,b,k in rows:
        a.append({"action":"row","track":f"{LIB}/{ar} - {t}.mp3","bpm":float(b),"camelot":k})
    a+=[{"action":"click","target":"TrackList","index":3},{"action":"key","key":"D1"},
        {"action":"analyse","deck":1,"seconds":360,"camelot":"8A","vocals":True},{"action":"play","deck":1},
        {"action":"wait","seconds":120},
        {"action":"click","target":"TrackList","index":5},{"action":"key","key":"D2"},
        dict({"action":"analyse","deck":2,"seconds":360,"camelot":"9A"},**({"vocals":True} if vocals2 else {})),{"action":"play","deck":2},
        {"action":"wait","seconds":45}]
    return a
a=clash_decks()+[shot("clash-ahead"),{"action":"wait","seconds":13},*[dict(shot(f"clash-soon-{i}"),seconds=0.4+0.15*i) for i in range(4)],{"action":"wait","seconds":3},shot("clash-now")]
write("vocal-clash",a)
write("vocal-clash-unknown",clash_decks(vocals2=False)+[shot("clash-unknown")])
# Memory cues and saved loops: deck 1 paused (P), then the "MemoryDemo" click target publishes its made-up memory
# (three memory cues, one named; two saved loops, one active; two hot cues; a running loop that is a saved loop) and
# slides the list out on its memory side. 2x, cropped by compose.py to deck 1.
a=base(x_sec=40, y_sec=5, theme=hero)+[{"action":"key","key":"P"},{"action":"wait","seconds":1.0},{"action":"click","target":"MemoryDemo"},
    {"action":"wait","seconds":0.6},shot("memory")]
write("memory",a)
# Hot-cue tab: both decks playing, then the "CuePanelsDemo" click target publishes made-up hot cues and memory cues and
# slides both panes out over the right of their decks; Esc then tucks them away, leaving the closed tabs (the edge of the
# list and the count), and the pointer on deck 1's tab brings out its numbered flags. 2x, cropped by compose.py to deck
# 1's right edge.
a=base(x_sec=40, y_sec=5, theme=hero)[:-1]+[{"action":"click","target":"CuePanelsDemo"},{"action":"wait","seconds":0.6},shot("cue-pane"),
    {"action":"key","key":"Escape"},{"action":"wait","seconds":0.6},shot("cue-tab"),
    {"action":"click","target":"CueTabHover"},{"action":"wait","seconds":0.6},shot("cue-hover")]
write("cue-pane",a)
# The controller guide with deck 1's jog wheel picked by a touch, in a 1920x1080 window, 1x. The guide is opened before the window grows: that click parks the pointer mid-window, which at full size would hover FX SELECT.
a=[{"action":"controller","on":True}]+apply_theme(hero)+[{"action":"click","target":"FaceplateButton"},{"action":"wait","seconds":1.0},
    {"action":"click","target":"WindowSize:1920x1080"},{"action":"gesture","event":"JogTouch","deck":1,"on":True},{"action":"wait","seconds":0.6},
    {"action":"gesture","event":"JogTouch","deck":1,"on":False},{"action":"wait","seconds":1.0},shot("faceplate",1)]
write("faceplate",a)
# Glance LOAD TO slots: one deck playing with the other empty (the target), then the playing deck as the
# target (caution), 2x. Cropped by compose.py.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
for ar,t,d,b,k in rows:
    a.append({"action":"row","track":f"{LIB}/{ar} - {t}.mp3","bpm":float(b),"camelot":k})
a+=[{"action":"click","target":"TrackList","index":3},{"action":"key","key":"D1"},
    {"action":"analyse","deck":1,"seconds":360,"camelot":"8A"},{"action":"play","deck":1},{"action":"wait","seconds":5},
    {"action":"database"},{"action":"key","key":"Space"},{"action":"wait","seconds":1.0},shot("slots-one-deck"),
    {"action":"key","key":"Right"},{"action":"wait","seconds":0.6},shot("slots-caution")]
write("slots",a)
# The same, but deck 1 loaded and left paused (no "play"): the paused mark and time.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
for ar,t,d,b,k in rows:
    a.append({"action":"row","track":f"{LIB}/{ar} - {t}.mp3","bpm":float(b),"camelot":k})
a+=[{"action":"click","target":"TrackList","index":3},{"action":"key","key":"D1"},
    {"action":"analyse","deck":1,"seconds":360,"camelot":"8A"},{"action":"wait","seconds":5},
    {"action":"database"},{"action":"key","key":"Space"},{"action":"wait","seconds":1.0},shot("slots-paused")]
write("slots-paused",a)
# Glance chips: search open on the fit-ranked list, then a crate chip, then that chip and a typed tag, then text that
# leaves nothing. A "database" step files the harness's made-up crates and tags into its demo database (the real services).
# The crate is a real click in the rail; the tag is typed ("#vocal"), since a second click would replace the crate's chip. (The search keys are off by default, so Tab and Enter would do nothing.)
def glance_open(theme):
    a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(theme)
    for ar,t,d,b,k in rows:
        a.append({"action":"row","track":f"{LIB}/{ar} - {t}.mp3","bpm":float(b),"camelot":k})
    a+=[{"action":"click","target":"TrackList","index":3},{"action":"key","key":"D1"},
        {"action":"analyse","deck":1,"seconds":360,"camelot":"8A"},{"action":"play","deck":1},{"action":"wait","seconds":5},
        {"action":"database"},{"action":"key","key":"Space"},{"action":"wait","seconds":1.0}]
    return a
def glance_chips(theme, slug):
    a=glance_open(theme)+[shot(f"glance-chips-{slug}-none")]
    a+=[{"action":"click","target":"SearchRail:Peak time"},{"action":"wait","seconds":0.8},shot(f"glance-chips-{slug}-crate")]
    a+=[{"action":"type","text":"#vocal "},{"action":"wait","seconds":0.8},shot(f"glance-chips-{slug}-both")]
    a+=[{"action":"type","text":"zzzq"},{"action":"wait","seconds":0.8},shot(f"glance-chips-{slug}-empty")]
    return a
write("glance-chips",glance_chips(hero,"hero"))
# Analyse button in the Track List strip: the whole demo library in the list, then a run part-way (ring and count).
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
a+=[{"action":"click","target":"LoadAllToTrackList"},shot("tracklist-analyse-idle"),
    {"action":"analysing","done":4,"total":12},{"action":"wait","seconds":0.5},shot("tracklist-analyse")]
write("tracklist-analyse",a)
# Glance Track List: search open, the Track List pinned above CRATES in the rail. (The demo Track List is empty and the
# search keys are off by default, so this shows the entry itself, not its chip.)
write("glance-track-list",glance_open(hero)+[shot("glance-track-list")])
# Glance row actions: search open, the highlighted first row showing its Deck 1, Deck 2 and Track List keys (the target
# deck's filled).
write("glance-row-actions",glance_open(hero)+[shot("row-actions-keys")])
# Glance initials and tokens: search open on the fit-ranked list, then initials (artist + title run), then a BPM range plus key.
write("glance-initials",glance_open(hero)+[{"action":"type","text":"mcem"},{"action":"wait","seconds":0.8},shot("glance-initials")])
write("glance-tokens",glance_open(hero)+[{"action":"type","text":"bpm:124-128 key:8a"},{"action":"wait","seconds":0.8},shot("glance-tokens")])
# Star ratings: three songs rated with one click each (they had no rating), then one click on a different star of a
# rated song only arms the change: the preview outline and its "Click again" tooltip, the saved rating untouched. 2x,
# cropped by compose.py to the Rating column.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
for ar,t,d,b,k in rows:
    a.append({"action":"row","track":f"{LIB}/{ar} - {t}.mp3","bpm":float(b),"camelot":k})
a+=[{"action":"click","target":"Star:0:4"},{"action":"click","target":"Star:1:3"},{"action":"click","target":"Star:2:5"},
    {"action":"click","target":"Star:3:2"},{"action":"click","target":"Star:1:5"},shot("rating-confirm")]
write("rating-confirm",a)
# Settings ▸ Settings…: the Backspin knobs and the AI assistant switch, 2x. "Assistant:…" says what the App would: the harness
# runs no MCP. The off and problem shots, and the ones on the lightest theme, are for looking at. Cropped by compose.py.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
a+=[{"action":"click","target":"Settings"},{"action":"wait","seconds":0.6},{"action":"click","target":"Assistant:on"},shot("settings-platter"),
    {"action":"click","target":"Assistant:off"},shot("settings-assistant-off"),
    {"action":"click","target":"Assistant:problem"},shot("settings-assistant-problem")]
write("settings",a)
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme("Front Line Assembly")
a+=[{"action":"click","target":"Settings"},{"action":"wait","seconds":0.6}]
for state in ["on","off","problem"]: a+=[{"action":"click","target":f"Assistant:{state}"},shot(f"settings-light-{state}")]
write("settings-light",a)
# A recording just stopped: the toast with the saved file's full path and "Click to open the folder", 2x. Cropped by
# compose.py.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
a+=[{"action":"click","target":"MixSaved"},{"action":"wait","seconds":0.6},shot("mix-saved")]
write("mix-saved",a)
# Settings ▸ Folders…: the Folders panel with its Music and Analysis rows and the Recording folder card, 2x. Cropped by compose.py.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
a+=[{"action":"click","target":"Folders"},{"action":"wait","seconds":0.6},shot("folders-panel")]
write("folders",a)
# Record the mix: the top bar an hour into a recording (the RecordMix click target publishes the App's state),
# the filled record dot and its H:MM:SS time left of the controller dot, 2x. Cropped by compose.py.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
a+=[{"action":"click","target":"RecordMix"},shot("record-mix")]
write("record-mix",a)
# The top bar's "?" at the far right, the way into the tour, 2x. Cropped by compose.py.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)+[shot("tour-help")]
write("tour-help",a)
# System report: the amber dot's report on a degraded machine (beats on the fallback, stems missing), 2x. Cropped by compose.py.
a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(hero)
a+=[{"action":"click","target":"SystemReport"},{"action":"wait","seconds":0.6},shot("system-report")]
write("system-report",a)
# Phrase transitions (capture.sh turns the optional feature on). 128 BPM: a bar is 1.875 s, and the demo grid's phrase lines
# are bars 2, 10, 18... Deck 1 plays; deck 2 is played to bar 10, paused (it spins down first) and queued with SHIFT + T for deck 1's bar 18. From just before
# the silent pre-roll the decks move in 50 ms steps, since a longer one is a jump of the playing deck and cancels the mix.
# The countdown chip with its pencil, the editor as it opens (Auto), then with 16 bars and stems on Ride, half-way between the IN and
# OUT markers, and after OUT, when both decks play on (the DJ stops the old one). The run's JSON (the .out file) has every stage,
# the decks' bars and which deck plays under "TransitionTimeline".
def steps(seconds): return [{"action":"wait","seconds":0.05}]*round(seconds/0.05)
def transition(name): return {"action":"click","target":f"Transition:{name}"}
queued=base(x_sec=1, y_sec=18.7, theme=hero)+[{"action":"key","key":"P","shifted":True}]+steps(1.2)+[
    {"action":"key","key":"T","shifted":True},{"action":"wait","seconds":0.5}]
a=queued+[shot("transition-queued"),transition("Pencil"),shot("transition-editor"),transition("Length16"),transition("StemRide"),
    shot("transition-editor-16"),transition("PrimaryButton"),{"action":"wait","seconds":9}]+steps(20)+[shot("transition-mixing")]
a+=steps(16)+[shot("transition-done",1)]
write("transition",a)
# The first-run tour's proof shots, 2x unless noted, on base() so both decks are loaded. "Tutorial:…" click targets
# drive the tour as its menu and cards do; "Tutorial:Step:<id>" plays the step's chapter and presses Next until it shows.
# Esc on a read step pauses the tour (it takes keys first), so a second Esc then reaches the tuner or search under it.
# The menu shot is last: finishing chapters leaves the tour in a state the other shots do not want.
TOUR=json.load(open(f"{HERE}/../../../src/Sholto.Interface.MainUI/Tutorial/tutorial.json"))
def tour(target): return {"action":"click","target":f"Tutorial:{target}"}
def tour_finish(chapter):
    steps=next(c["steps"] for c in TOUR["chapters"] if c["id"]==chapter)
    return [tour(f"Chapter:{chapter}")]+[tour("Next")]*len(steps)
esc={"action":"key","key":"Escape"}
a=base()
a+=[tour("Welcome"),{"action":"wait","seconds":0.6},shot("tour-welcome"),esc]
a+=[tour("Step:library.headers"),{"action":"wait","seconds":0.6},shot("tour-library"),shot("tour-1x",1)]
a+=[tour("Step:load.pick"),{"action":"wait","seconds":0.6},shot("tour-try")]
a+=[tour("Step:mixing.mute"),{"action":"wait","seconds":0.6},shot("tour-deck2")]
a+=[tour("Step:settings.keys"),{"action":"wait","seconds":0.6},shot("tour-centred")]
# The tuner and search are opened by the DJ, not the tour: open them first, then show the step that points inside.
a+=[{"action":"key","key":"G"},{"action":"wait","seconds":0.6},tour("Step:tuner.half"),{"action":"wait","seconds":0.6},
    shot("tour-tuner"),esc,esc]
a+=[{"action":"key","key":"Space"},{"action":"wait","seconds":1.0},tour("Step:search.fit"),{"action":"wait","seconds":0.6},
    shot("tour-search"),esc,esc]
# Bare mode: the controller guide open (its button, as controller.open asks), then the step that lights PLAY / PAUSE.
a+=[{"action":"click","target":"FaceplateButton"},{"action":"wait","seconds":0.6},tour("Step:controller.play"),
    {"action":"wait","seconds":0.6},shot("tour-controller"),esc]
a+=tour_finish("screen")+tour_finish("library")+[tour("Menu"),{"action":"wait","seconds":0.6},shot("tour-menu")]
write("tour",a)

# Section band on the main waveform: deck 1 playing with the made-up sections' colours as a thin band along the top of the
# waveform, the next section coming up on both it and the minimap (a plain section, then a drop). 2x, cropped by compose.py to deck 1's minimap and waveform.
a=base(x_sec=56, y_sec=5, theme=hero)[:-1]+[{"action":"wait","seconds":0.6},shot("waveform-sections")]
write("waveform-sections",a)

# Set lists: the harness's made-up set ("SetLists") with its own demo songs (set-tracks.tsv), so the decks hold the songs the
# set names. capture.sh runs the set-*.json scenarios with set lists on, in a 1440x1038 window. Two pictures: the set being
# looked over, its third join open, songs 1 and 2 on the decks; and the set
# followed, song 3 on deck 1, the join into song 4 queued.
SETLIB=f"{S}/set-library"
setrows=[l.rstrip('\n').split('\t') for l in open(f"{HERE}/set-tracks.tsv")]
def set_decks(first, second):
    a=[{"action":"scan","dir":SETLIB},{"action":"controller","on":True}]
    # The Track List opens sorted by artist: a song's row is its place in that order.
    order=sorted(r[0] for r in setrows)
    decks=((1,setrows[first]),(2,setrows[second]))
    for deck,row in decks:
        a+=[{"action":"click","target":"TrackList","index":order.index(row[0])},{"action":"key","key":f"D{deck}"}]
    # Loading runs the real key analyser, which finds a key in the silence: the made-up analysis goes in last.
    a+=[{"action":"wait","seconds":1}]+apply_theme(hero)
    for ar,t,d,b,k in setrows:
        a.append({"action":"row","track":f"{SETLIB}/{ar} - {t}.mp3","bpm":float(b),"camelot":k})
    for deck,(ar,t,d,b,k) in decks:
        a+=[{"action":"analyse","deck":deck,"seconds":float(d),"bpm":float(b),"camelot":k}]
    return a+[{"action":"click","target":"SetLists"},{"action":"click","target":"Named:ShowSetListButton"}]
a=set_decks(0,1)+[{"action":"click","target":"Named:JoinButton","index":2},{"action":"wait","seconds":1},shot("set-review")]
a+=[{"action":"key","key":"Escape"},{"action":"click","target":"Named:SetNameButton"},{"action":"wait","seconds":0.6},shot("set-picker")]
write("set-review",a)
# The open and closed join leaves the pointer on the list, off the top bar.
a=set_decks(2,3)+[{"action":"click","target":"Named:JoinButton","index":5},{"action":"click","target":"Named:OpenJoinButton"},{"action":"click","target":"SetPlay:Armed"},{"action":"wait","seconds":1},shot("set-playing")]
write("set-playing",a)
