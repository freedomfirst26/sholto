"""Writes the harness scenarios behind the marketing-site animations and stills.

Usage: scenarios.py WORKDIR. Expects WORKDIR/library (made by capture.sh from ../DocScreenshots/tracks.tsv);
writes WORKDIR/sc/*.json, whose screenshots land in WORKDIR/raw/<scenario>-NN.png (and encode.py reads them).
Sequences are shot at 1x: back-to-back 2x screenshots alternate (every other frame renders at 1x in a 2x canvas).
Single 2x/3x stills are fine. While the decks stand still, every other 1x shot can also show the chain between the
decks as it was before it locked (the renderer keeps two buffers), so the stem clips take two shots per state. The songs, artists and the decks' analysis are made up: no real music."""
import json, os, sys
HERE=os.path.dirname(os.path.abspath(__file__))
S=os.path.abspath(sys.argv[1]); LIB=f"{S}/library"
ROWS=[l.rstrip("\n").split("\t") for l in open(f"{HERE}/../DocScreenshots/tracks.tsv")]
BAR=240.0/128  # the made-up analysis runs at 128 BPM from 0 s
THEMES=["Classic","Serato","Front Line Assembly","Silence Groove","Jeremy Soule","Type O Negative",
        "The Birthday Massacre","Pantera","Dimmu Borgir","Aphex Twin","The Prodigy"]
SITE_THEMES=["The Birthday Massacre","Classic","Aphex Twin","Type O Negative","The Prodigy","Serato"]
HERO="The Birthday Massacre"
def apply_theme(n):
    i=THEMES.index(n)
    return [{"action":"click","target":"LayoutWizard"},{"action":"key","key":"Home"}]+[{"action":"key","key":"Right"}]*i+[
        {"action":"key","key":"Enter"},{"action":"key","key":"D1"},{"action":"key","key":"Enter"}]
def shot(name,scale=1,sec=None):
    d={"action":"screenshot","out":f"{S}/raw/{name}.png","scale":scale}
    if sec is not None: d["seconds"]=sec
    return d
def lib(theme=HERO):
    a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(theme)
    return a+[{"action":"row","track":f"{LIB}/{ar} - {t}.mp3","bpm":float(b),"camelot":k} for ar,t,_,b,k in ROWS]
def deck(a,n,row,wait):
    """Loads list row `row` onto deck n with its key and a made-up analysis, and plays it."""
    return a+[{"action":"click","target":"TrackList","index":row},{"action":"key","key":f"D{n}"},
        {"action":"analyse","deck":n,"seconds":360,"camelot":ROWS[row][4],"vocals":False},{"action":"play","deck":n},{"action":"wait","seconds":wait}]
# The made-up song repeats every 120 s: groove 7.5-30 s, build to 45, break to 60, drop 64-94, groove to 109.
# Deck 1 starts 24 bars ahead, so with deck 2 at 36 s (its build) deck 1 is at 81 s (its drop) on the same downbeats.
# "CuePanelsDemo" gives both songs made-up cues and slides their lists out; Esc tucks them away, leaving the coloured tabs.
# "vocals": False is a vocal map with nothing sung, so no vocal-clash badge shows.
def decks(a,x=24*BAR,y=36,cues=True):
    a=deck(deck(a,1,3,x),2,5,y)+[{"action":"click","target":"TrackList","index":4}]
    if cues: a+=[{"action":"click","target":"CuePanelsDemo"},{"action":"key","key":"Escape"},{"action":"wait","seconds":0.6}]
    return a
def search_open(a): return deck(a,1,3,5)+[{"action":"database"},{"action":"key","key":"Space"},{"action":"wait","seconds":1.0}]
def write(n,a):
    os.makedirs(f"{S}/sc",exist_ok=True); os.makedirs(f"{S}/raw",exist_ok=True)
    json.dump({"actions":a},open(f"{S}/sc/{n}.json","w"),indent=1)

# decks: one bar of both decks playing, waveforms scrolling
a=decks(lib())
for i in range(24): a+=[{"action":"wait","seconds":BAR/24},shot(f"decks-{i:02d}",1,0.05)]
write("decks",a)
# search: initials typed letter by letter
a=search_open(lib())+[shot("search-00",1,0.6)]
for i,ch in enumerate("mcem"): a+=[{"action":"type","text":ch},shot(f"search-{i+1:02d}",1,0.6)]
write("search",a)
# searchrow: the highlighted search row with its load keys, one 2x still
write("searchrow",search_open(lib())+[shot("searchrow",2,0.6)])
# stems: deck 1 playing; pad mutes VOX, then DRMS, then both come back (two settled shots per state)
a=decks(lib()); n=0; s=[]
def SS():
    global n; r=shot(f"stems-{n:02d}",1,0.15); n+=1; return r
s+=[SS(),SS()]
for g in (1,0,0,1): s+=[{"action":"gesture","event":"StemToggle","deck":1,"group":g},SS(),SS()]
write("stems",a+s)
# stemeq: Shift + the EQ knobs ride the stem levels. HI = vocals, MID = instrumental, LOW = drums; knob centre (0.5) is full level, fully left is silent.
# No cues: their names would sit under the captions. Shift is held throughout and the knobs are driven as the controller's EQ turns (the real EqMoved gesture); the chips under the disc fade with the level.
a=decks(lib(),cues=False); n=0; s=[{"action":"gesture","event":"DeckShift","deck":1,"on":True}]
def SE():
    global n; n+=1; return [shot(f"stemeq-{n-1:02d}{b}",1,0.15) for b in "ab"]
def knob(band,v): return {"action":"gesture","event":"EqMoved","deck":1,"band":band,"value":v}
s+=SE()+SE()
for v in (0.4,0.3,0.2,0.1,0.0): s+=[knob("High",v)]+SE()
s+=SE()
for v in (0.1,0.2,0.3,0.4,0.5): s+=[knob("High",v)]+SE()
for v in (0.4,0.3,0.2,0.1,0.0): s+=[knob("Low",v)]+SE()
s+=SE()
for v in (0.1,0.2,0.3,0.4,0.5): s+=[knob("Low",v)]+SE()
s+=SE()
write("stemeq",a+s)
# backspin: deck 1 platter whipped back, then released
b=decks(lib())
for i in range(4): b+=[{"action":"wait","seconds":0.05},shot(f"backspin-{i:02d}",1,0.05)]
b+=[{"action":"gesture","event":"JogTouch","deck":1,"on":True}]
for k in range(120): b+=[{"action":"gesture","event":"JogRotated","deck":1,"delta":-120},{"action":"wait","seconds":0.016}]
b+=[{"action":"gesture","event":"JogTouch","deck":1,"on":False}]
for d in (-300,-240,-180,-120,-80,-40,-20): b+=[{"action":"gesture","event":"JogRotated","deck":1,"delta":d},{"action":"wait","seconds":0.03}]  # free-spinning platter after release
for i in range(4,34): b+=[{"action":"wait","seconds":0.05},shot(f"backspin-{i:02d}",1,0.05)]
write("backspin",b)
# tryon: the Layout Wizard wears each of the 11 themes in turn (frame i = THEMES[i])
a=decks(lib())+[{"action":"click","target":"LayoutWizard"},{"action":"key","key":"Home"}]
for i in range(len(THEMES)): a+=[shot(f"tryon-{i:02d}",1),{"action":"key","key":"Right"}]
write("tryon",a)
# themes: both decks playing, each site theme applied, one 2x still each (single stills, so 2x is safe)
a=decks(lib())
for t in SITE_THEMES: a+=apply_theme(t)+[shot("theme-"+t.replace(' ','_'),2)]
write("themes",a)
# magnet: deck 1 = x+y, deck 2 = y; x = whole bars + 40 ms, so the discs sit on the same downbeat
write("magnet",decks(lib(),x=24*BAR+0.04)+[shot("magnet",3)])
# waveform: 3-BAND at 2x, without cues so nothing covers the section names
write("waveform",decks(lib(),cues=False)+[shot("waveform-3band",2)])
# faceplate: the on-screen controller guide in a 1200x750 window, deck 1's jog wheel picked by a touch. The guide opens
# before the window changes size: that click parks the pointer mid-window.
write("faceplate",[{"action":"controller","on":True}]+apply_theme(HERO)+[{"action":"click","target":"FaceplateButton"},{"action":"wait","seconds":1.0},
    {"action":"click","target":"WindowSize:1200x750"},{"action":"gesture","event":"JogTouch","deck":1,"on":True},{"action":"wait","seconds":0.6},
    {"action":"gesture","event":"JogTouch","deck":1,"on":False},{"action":"wait","seconds":1.0},shot("faceplate",2)])
# assistant: what the app shows while the DJ talks to an assistant (site/ai-demo.js holds the chat, timed to this clip).
# Deck 1 plays its drop and deck 2 is empty. Midnight Circuit lands on deck 2 at its own 126, then BEAT SYNC makes it 128; the
# playhead goes to its drop with a named cue there; the DJ presses PLAY on deck 1's next phrase line (bar 42). 10 frames a
# second. The harness runs no MCP: each step does what that tool's Command does in the app. Three scenarios that carry on
# from one another, so they can run at once.
FPS,LOAD,SYNC,CUE,PLAY,END=10,44,54,112,150,200   # frame numbers
def assistant(part,first,end):
    a=deck([{"action":"click","target":"WindowSize:860x900"}]+lib(),1,3,34*BAR+first/FPS)
    if first>=LOAD: a+=[{"action":"click","target":"TrackList","index":0},{"action":"key","key":"D2"},
        {"action":"analyse","deck":2,"seconds":372,"bpm":126,"camelot":"8A","vocals":False}]
    a+=[{"action":"click","target":"TrackList","index":4}]
    sync={"action":"gesture","event":"BeatSyncPressed","deck":2}
    if first>SYNC: a+=[sync]
    for n in range(first,end):
        if n==SYNC: a+=[sync]
        if n==CUE: a+=[{"action":"click","target":"AssistantCue"}]
        if n==PLAY: a+=[{"action":"gesture","event":"PlayPressed","deck":2}]
        a+=[shot(f"assistant-{n:03d}",1,0.03),{"action":"wait","seconds":1/FPS}]
    if end==END: a+=[shot("assistant-2x",2)]
    write(f"assistant-{part}",a)
assistant("empty",0,LOAD); assistant("load",LOAD,CUE); assistant("cue",CUE,END)
