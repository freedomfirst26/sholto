"""Crops, labels and encodes the raw harness captures into the WebP images under pictures/.

Usage: compose.py WORKDIR PICTURES_DIR. Needs Pillow (python3-pil) and the Noto Sans font (DejaVu Sans if it is missing)."""
import glob, json, os, sys
from PIL import Image, ImageDraw, ImageFont
R=f"{os.path.abspath(sys.argv[1])}/raw"; P=sys.argv[2]
F="/usr/share/fonts/truetype/noto/NotoSans-Bold.ttf"
if not os.path.exists(F): F="/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
BG=(18,12,26)
def load(n): return Image.open(f"{R}/{n}.png").convert("RGB")
def crop(im, box, s):  # box in window (1x) coordinates
    return im.crop(tuple(int(v*s) for v in box))
def save(im, name, q=90, to=P):
    path=f"{to}/{name}.webp"; im.save(path,"WEBP",quality=q,method=6); print(name, im.size, os.path.getsize(path)//1024,"KB")
def label(im, text, xy, size):
    d=ImageDraw.Draw(im); f=ImageFont.truetype(F,size)
    x,y=xy; l,t,r,b=d.textbbox((x,y),text,font=f); pad=int(size*.45)
    d.rounded_rectangle((l-pad,t-pad,r+pad,b+pad),radius=pad,fill=(0,0,0)); d.text((x,y),text,font=f,fill=(255,255,255))

hero=load("main-The_Birthday_Massacre")
# Theme montage, 3x2, 2x: per theme its name on its own accent colour, then the track list's title, BPM and key columns down
# to the selected row, then deck 1's disc and title with only the faded start of the waveform (its colours are the same in
# every theme, so more of it makes the tiles look alike). Six of the eleven, picked by eye as the ones furthest apart.
# Window coordinates measured from the 1060x900 harness shot: column headers from y 70, the selected row ends at y 239, deck 1's
# waveform row starts at y 364, the stem chips end at y 555. Re-measure when the layout changes.
names=["The Birthday Massacre","Silence Groove","The Prodigy","Aphex Twin","Serato","Dimmu Borgir"]
THEMES=f"{os.path.dirname(os.path.abspath(__file__))}/../../../src/Sholto.Interface.MainUI/Themes"
accents={t["name"]:t["accent"] for t in (json.load(open(f)) for f in glob.glob(f"{THEMES}/*.json")) if "name" in t and "accent" in t}
g,band=36,96; f=ImageFont.truetype(F,64); tiles=[]
for n in names:
    im=load(f"theme-{n.replace(' ','_')}"); a=crop(im,(395,70,865,239),2); b=crop(im,(0,372,470,564),2)
    t=Image.new("RGB",(a.width,band+a.height+b.height),accents[n]); t.paste(a,(0,band)); t.paste(b,(0,band+a.height))
    ImageDraw.Draw(t).text((t.width//2,band//2),n,font=f,fill=(0,0,0),anchor="mm"); tiles.append(t)
w,h=tiles[0].size; m=Image.new("RGB",(3*w+2*g,2*h+g),(140,140,146))  # mid grey: the gaps show on a light and a dark page
for i,t in enumerate(tiles): m.paste(t,(i%3*(w+g),i//3*(h+g)))
save(m.resize((1800,m.height*1800//m.width),Image.LANCZOS),"themes-montage")
# wizard steps, 2x captures, panel crops with a margin
save(crop(load("wiz-theme"),(130,140,1070,760),2),"wizard-theme")
save(crop(load("wiz-wave"),(130,186,1070,713),2),"wizard-waveform")
# waveform style cards close-up. 2x: a modal shot at 3x draws the dialog at 1x in the corner and the rest black.
# Window coordinates: the two style cards, from the top of the cards to the bottom of the legends.
save(crop(load("wiz-wave"),(170,311,1030,601),2),"wizard-waveform-closeup")
# Window rows (1x) of the layout, top down: top bar + hint, column headers, track list, then per deck a
# section map strip above the waveform row. DECK1_WAVE is the deck 1 waveform row, below its section map.
DECK1_WAVE=(402,618)
# 3-BAND vs RGB on a deck, 3x, deck 1 waveform
a=crop(load("main-3band"),(380,DECK1_WAVE[0],1200,DECK1_WAVE[1]),3); b=crop(load("main-rgb"),(380,DECK1_WAVE[0],1200,DECK1_WAVE[1]),3)
c=Image.new("RGB",(a.width,a.height*2+12),BG); c.paste(a,(0,0)); c.paste(b,(0,a.height+12))
label(c,"3-BAND",(36,a.height-90),44); label(c,"RGB",(36,2*a.height+12-90),44)
save(c.resize((c.width*2//3,c.height*2//3),Image.LANCZOS),"waveform-styles",to=R)  # not published
# annotated guide from the hero
an=hero.copy(); d=ImageDraw.Draw(an); s=2; f=ImageFont.truetype(F,44); Y=(255,214,0)
# Boxes in window (1x) coordinates, numbered as docs/README.md "What's on screen". Deck 1 is the upper pair.
# Rows: top bar 0-31, hint line to 60, column headers 66-92, track list 93-327, section map 333-401,
# deck 1 row 402-618 (disc and chips left, title and key chip middle, waveform right of x 384).
boxes=[(1,(2,2,1198,31),(300,2)),(2,(2,66,1198,92),(600,64)),(3,(2,95,1198,327),(300,130)),
       (4,(2,333,1198,401),(600,330)),(5,(12,423,168,594),(125,415)),(6,(172,468,384,555),(300,495)),(7,(386,404,1198,618),(400,410))]
for n,b,(tx,ty) in boxes:
    d.rectangle(tuple(v*s for v in b),outline=Y,width=6)
    l,t,r,bb=d.textbbox((tx*s,ty*s),str(n),font=f); d.rectangle((l-10,t-8,r+10,bb+8),fill=(0,0,0)); d.text((tx*s,ty*s),str(n),font=f,fill=Y)
save(an,"sholto-guide-annotated",to=R)  # not published
# live theme try-on animation: the wizard with the track list blurred behind it. Cropped to stop at the panel's foot, so the
# decks' waveforms, which keep their colours, stay out of it.
frames=[crop(load(f"tryon-{i:02d}"),(100,20,1100,740),2).resize((1000,720),Image.LANCZOS) for i in range(11)]
path=f"{P}/theme-tryon.webp"; frames[0].save(path,"WEBP",save_all=True,append_images=frames[1:],duration=1100,loop=0,quality=80,method=6)
print("theme-tryon", os.path.getsize(path)//1024,"KB")
# Glance deck slots: the header strip, full width, 2x, one deck playing with the other empty (the target), then the same deck loaded and paused
box=(66,70,1134,150)
a=crop(load("slots-one-deck"),box,2)
d=crop(load("slots-paused"),box,2)
c=Image.new("RGB",(a.width,a.height*2+8),BG); c.paste(a,(0,0)); c.paste(d,(0,a.height+8))
save(c,"glance-slots")
# Glance row actions: the side list's top and the first rows, the highlighted one showing its load keys, 2x
save(crop(load("row-actions-keys"),(50,210,1150,390),2),"glance-row-actions")
# Glance chips: the query box with a crate chip and a typed tag, the rail's active crate and the narrowed list, 2x.
# Search window coordinates measured from the harness shot: the panel runs x 60-1140, y 68-832; deck slots to y 152, query
# box y 161-203, column headings from y 212. Re-measure when the search window changes
save(crop(load("glance-chips-hero-both"),(50,152,1150,552),2),"glance-chips")
# Glance Track List: the rail with the Track List pinned above CRATES, 2x
save(crop(load("glance-track-list"),(50,152,470,492),2),"glance-track-list")
save(crop(load("glance-initials"),(50,152,1150,452),2),"glance-initials")
save(crop(load("glance-tokens"),(50,152,1150,452),2),"glance-tokens")
# Settings ▸ Settings…: the whole panel (the two Backspin knobs and the AI assistant switch), 2x, then the switch's card
# alone. Window coordinates measured from the harness shot: the panel runs x 300-900, y 187-713, the card x 323-877, y 533-608.
save(crop(load("settings-platter"),(290,177,910,723),2),"settings-platter-feel")
save(crop(load("settings-platter"),(313,523,887,618),2),"ai-assistant-switch")
# A recording just stopped: the toast with the saved file's full path and "Click to open the folder", 2x. The toast
# runs x 337-863, y 805-859.
save(crop(load("mix-saved"),(325,795,875,869),2),"mix-saved-toast")
# Settings ▸ Folders…: the Folders panel with its Music and Analysis rows, 2x
save(crop(load("folders-panel"),(290,210,910,685),2),"folders-panel")
# Record the mix: the right of the top bar while recording (controller guide, the filled record dot, 1:02:03, the
# controller dot, the tour's "?"), 2x
save(crop(load("record-mix"),(950,0,1200,32),2),"record-mix")
# The tour's "?": the right end of the top bar (status dots, controller guide icon, the "?"), 2x
save(crop(load("tour-help"),(1005,0,1200,32),2),"tour-help")
# Empty Track List: the empty state in the middle of the window, 2x
save(crop(load("tracklist-empty"),(300,70,900,300),2),"tracklist-empty")
# System report: the whole panel (verdict banner, three capability cards), 2x
save(crop(load("system-report"),(280,113,920,787),2),"system-report")
# The tour: the library.headers step, its amber ring round the column headings and the card below them, with 24 px of
# margin above and 6 px below (the section map starts there), 2x. Measured from the harness shot (window coordinates):
# the ring runs the full width from y 62 to 108, the card from y 137 to 290. Re-measure when the layout or the card changes.
save(crop(load("tour-library"),(0,62-24,1200,290+6),2),"tour-library")
# Magnalock's switch: the strip between the decks, from the chain to the offset, on (open chain) above off (slashed), 2x.
# Window coordinates: the strip runs y 582-618 at 1200x900, the chain centred on x 395. Re-measure when the layout changes.
ms=[crop(load(n),(360,582,850,618),2) for n in ("magnalock-on","magnalock-off")]
c=Image.new("RGB",(ms[0].width,ms[0].height*2+12),BG); c.paste(ms[0],(0,0)); c.paste(ms[1],(0,ms[0].height+12))
save(c,"magnalock-switch")
# Key lock: each deck's title, key chip and lock, deck 1 (Key lock off, open padlock) above deck 2 (on, closed padlock
# in the accent), 2x. Window coordinates measured from the harness shot: the deck 1 key chip is centred on y 498, deck 2's on
# y 814 (each crop takes the title above it). Re-measure when the deck layout changes.
k=load("key-lock"); a=crop(k,(160,400,400,520),2); b=crop(k,(160,716,400,836),2)
c=Image.new("RGB",(a.width,a.height*2+12),BG); c.paste(a,(0,0)); c.paste(b,(0,a.height+12))
save(c,"key-lock")
# Memory cues and saved loops: deck 1's section map and waveform row with the slide-out on its memory side, 2x.
# Window coordinates measured from the harness shot: deck 1's section map labels from y 298, its waveform row ending at
# y 584. Re-measure when the deck layout changes.
save(crop(load("memory"),(0,296,1200,584),2),"memory-cues")
# Hot-cue tab: deck 1's right edge with the tab closed, hovered, then with the list slid out, stacked, 2x.
# Window coordinates measured from the harness shot: the pane and its tab run x 966-1200, y 364-582; the crop starts at
# x 860, the waveform row ends at y 582. Re-measure when the deck layout changes.
shots=[crop(load(n),(860,364,1200,582),2) for n in ("cue-tab","cue-hover","cue-pane")]
t=shots[0]; c=Image.new("RGB",(t.width,t.height*3+24),BG)
for i,s in enumerate(shots): c.paste(s,(0,i*(t.height+12)))
save(c,"cue-tab")
# The controller guide, whole window, 1x
save(load("faceplate"),"sholto-faceplate")
# Stem down greys its band: deck 1's disc and stem chips with every stem up, then with SHIFT + LOW turned to silence
# (drums down: the bass glow goes grey), 2x. Window coordinates measured from the harness shot: deck 1's disc from
# x 12, y 388 to the chips' bottom at y 560. Re-measure when the deck layout changes.
a=crop(load("stem-bands-up"),(12,388,168,560),2); b=crop(load("stem-bands-down"),(12,388,168,560),2)
c=Image.new("RGB",(a.width*2+12,a.height),BG); c.paste(a,(0,0)); c.paste(b,(a.width+12,0))
save(c,"stem-band-down")
# Stems being made: deck 1's disc, title and status chip, 2x. Window coordinates as for the stem bands above, wide enough for the title.
save(crop(load("stems-making"),(12,388,400,560),2),"stems-processing")
# Vocal clash: both decks' waveform rows and the badge between them, a clash 2 bars ahead hatched red on both, 2x.
# Window coordinates measured from the harness shot: deck 1's waveform row from y 365 to deck 2's bottom at 900.
soon=max((load(f"clash-soon-{i}") for i in range(4)),key=lambda im:sum(crop(im,(856,587,1084,613),2).resize((1,1),Image.BOX).getpixel((0,0))))
save(crop(soon,(0,365,1200,900),2),"vocal-clash")
# The badge's three faces, stacked: counting down (8 bars), clashing now, no vocal map. Window coordinates: the badge
# sits at x 856-1084, y 587-613 in the strip between the decks. Re-measure when the layout changes.
bs=[crop(load(n),(850,583,1090,617),2) for n in ("clash-ahead","clash-now","clash-unknown")]
c=Image.new("RGB",(bs[0].width,sum(b.height for b in bs)+16),BG)
for i,b in enumerate(bs): c.paste(b,(0,i*(b.height+8)))
save(c,"vocal-clash-badges")
# Star ratings: the Track List's Track to Rating columns, rows 1-4; the second row (rated 3) shows an armed 5-star change.
save(crop(load("rating-confirm"),(390,68,1200,200),2),"rating-confirm")
# Track List strip with the analyse button part-way through a run (ring, stop square, count), 2x
save(crop(load("tracklist-analyse"),(0,34,340,66),2),"tracklist-analyse")
# Section colours on the main waveform: deck 1's minimap and waveform row, 2x. Window coordinates measured from the
# harness shot: deck 1's minimap labels from y 296, the waveform row ending at y 584. Re-measure when the deck layout changes.
save(crop(load("waveform-sections"),(0,296,1200,584),2),"waveform-sections")
# Phrase transitions: the TRANSITION editor, 2x (the panel in the middle of the window), and the two decks between the IN and OUT
# markers with the chip counting down between them, 2x. The panel's crop was measured on an older editor: re-measure it from the
# first shot. The decks run from deck 1's section map at y 296 to deck 2's bottom at 900.
save(crop(load("transition-editor"),(290,256,910,644),2),"transition-editor")
save(crop(load("transition-mixing"),(0,296,1200,900),2),"transition-mixing")

# Set lists (1440x1038 window, rows from y 68): the list with its third join open, down to deck 1's section map (y 438-502),
# where the join of the two loaded songs is marked, 2x; and the whole window while the set is followed and its next join is queued.
save(crop(load("set-review"),(0,30,1440,502),2),"set-list-join")
save(load("set-playing"),"set-list-playing")
