"""Crops, labels and encodes the raw harness captures into the WebP images under pictures/.

Usage: compose.py WORKDIR PICTURES_DIR. Needs Pillow (python3-pil) and the Noto Sans font."""
import sys, os
from PIL import Image, ImageDraw, ImageFont
R=f"{os.path.abspath(sys.argv[1])}/raw"; P=sys.argv[2]
F="/usr/share/fonts/truetype/noto/NotoSans-Bold.ttf"
BG=(18,12,26)
def load(n): return Image.open(f"{R}/{n}.png").convert("RGB")
def crop(im, box, s):  # box in window (1x) coordinates
    return im.crop(tuple(int(v*s) for v in box))
def save(im, name, q=90):
    path=f"{P}/{name}.webp"; im.save(path,"WEBP",quality=q,method=6); print(name, im.size, os.path.getsize(path)//1024,"KB")
def label(im, text, xy, size):
    d=ImageDraw.Draw(im); f=ImageFont.truetype(F,size)
    x,y=xy; l,t,r,b=d.textbbox((x,y),text,font=f); pad=int(size*.45)
    d.rounded_rectangle((l-pad,t-pad,r+pad,b+pad),radius=pad,fill=(0,0,0)); d.text((x,y),text,font=f,fill=(255,255,255))

hero=load("main-The_Birthday_Massacre"); save(hero,"sholto-hero")
# montage 2x2
names=[("main-The_Birthday_Massacre","The Birthday Massacre"),("main-Classic","Classic"),("main-Aphex_Twin","Aphex Twin"),("main-Type_O_Negative","Type O Negative")]
g=16; w,h=1200,900; m=Image.new("RGB",(2*w+3*g,2*h+3*g),BG)
for i,(n,t) in enumerate(names):
    im=load(n).resize((w,h),Image.LANCZOS); d0=ImageDraw.Draw(im); tw=d0.textlength(t,font=ImageFont.truetype(F,28)); label(im,t,(w-int(tw)-30,h-56),28)
    m.paste(im,(g+(i%2)*(w+g), g+(i//2)*(h+g)))
save(m,"themes-montage")
# wizard steps, 2x captures, panel crops with a margin
save(crop(load("wiz-theme"),(130,140,1070,760),2),"wizard-theme")
save(crop(load("wiz-wave"),(130,186,1070,713),2),"wizard-waveform")
# waveform style cards close-up. 2x: a modal shot at 3x draws the dialog at 1x in the corner and the rest black.
# Window coordinates: the two style cards, from the top of the cards to the bottom of the legends.
save(crop(load("wiz-wave"),(170,306,1030,596),2),"wizard-waveform-closeup")
# Window rows (1x) of the layout, top down: top bar + hint, column headers, track list, then per deck a
# section map strip above the waveform row. DECK1_WAVE is the deck 1 waveform row, below its section map.
DECK1_WAVE=(402,618)
# 3-BAND vs RGB on a deck, 3x, deck 1 waveform
a=crop(load("main-3band"),(380,DECK1_WAVE[0],1200,DECK1_WAVE[1]),3); b=crop(load("main-rgb"),(380,DECK1_WAVE[0],1200,DECK1_WAVE[1]),3)
c=Image.new("RGB",(a.width,a.height*2+12),BG); c.paste(a,(0,0)); c.paste(b,(0,a.height+12))
label(c,"3-BAND",(36,a.height-90),44); label(c,"RGB",(36,2*a.height+12-90),44)
save(c.resize((c.width*2//3,c.height*2//3),Image.LANCZOS),"waveform-styles")
# magnet: discs, chain-link icon and the green downbeat glow, 3x
mg=crop(load("magnet"),(0,412,860,900),3); save(mg.resize((mg.width*2//3,mg.height*2//3),Image.LANCZOS),"magnet-snap")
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
save(an,"sholto-guide-annotated")
# live theme try-on animation
frames=[Image.open(f"{R}/tryon-{i:02d}.png").convert("RGB").resize((960,720),Image.LANCZOS) for i in range(11)]
path=f"{P}/theme-tryon.webp"; frames[0].save(path,"WEBP",save_all=True,append_images=frames[1:],duration=1100,loop=0,quality=80,method=6)
print("theme-tryon", os.path.getsize(path)//1024,"KB")
# Glance deck slots: the header strip, full width, 52 px slots, 2x, one deck playing with the other empty (the target), then the same deck loaded and paused
box=(96,112,1104,182)
a=crop(load("slots-one-deck"),box,2)
d=crop(load("slots-paused"),box,2)
c=Image.new("RGB",(a.width,a.height*2+8),BG); c.paste(a,(0,0)); c.paste(d,(0,a.height+8))
save(c,"glance-slots")
# Glance row actions: the side list's top and the first rows, the highlighted one showing its load keys, 2x
save(crop(load("row-actions-keys"),(92,240,1013,420),2),"glance-row-actions")
# Glance chips: the query box with a crate and a tag chip, the rail's active items and the narrowed list, 2x
save(crop(load("glance-chips-hero-both"),(100,180,1100,580),2),"glance-chips")
# Glance Track List: the rail with the Track List pinned above CRATES, 2x
save(crop(load("glance-track-list"),(100,180,520,520),2),"glance-track-list")
save(crop(load("glance-initials"),(100,180,1100,580),2),"glance-initials")
save(crop(load("glance-tokens"),(100,180,1100,580),2),"glance-tokens")
# Settings ▸ Platter feel: the whole panel (the Backspin time and Backspin distance knobs), 2x. Window coordinates measured from the harness shot: the panel runs x 301-899, y 236-659.
save(crop(load("settings-platter"),(290,226,910,670),2),"settings-platter-feel")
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
# The tour: the library.headers step, its amber ring round the column headings and the card below them, 24 px of
# margin round both, 2x. Measured from the harness shot (window coordinates): the ring runs the full width from y 38
# to 84, the card from y 113 to 266. Re-measure when the layout or the card changes.
save(crop(load("tour-library"),(0,38-24,1200,266+24),2),"tour-library")
# Key lock: each deck's title, key chip and lock, deck 1 (Key lock off, open padlock) above deck 2 (on, closed padlock
# in the accent), 2x. Window coordinates measured from the harness shot: the deck 1 key chip is centred on y 498, deck 2's on
# y 814 (each crop takes the title above it). Re-measure when the deck layout changes.
k=load("key-lock"); a=crop(k,(160,400,400,520),2); b=crop(k,(160,716,400,836),2)
c=Image.new("RGB",(a.width,a.height*2+12),BG); c.paste(a,(0,0)); c.paste(b,(0,a.height+12))
save(c,"key-lock")
# Auto gain: the same crop as Key lock, on the shot where deck 1 is a loud master turned down (-3.5 dB) and deck 2 a
# quiet one turned up (+4.0 dB): title, key chip, lock and the auto gain chip, deck 1 above deck 2, 2x. Re-measure with
# the Key lock crop.
k=load("auto-gain"); a=crop(k,(160,400,400,520),2); b=crop(k,(160,716,400,836),2)
c=Image.new("RGB",(a.width,a.height*2+12),BG); c.paste(a,(0,0)); c.paste(b,(0,a.height+12))
save(c,"auto-gain")
# Memory cues and saved loops: deck 1's section map and waveform row with the memory panel open over the disc, 2x.
# Window coordinates measured from the harness shot: deck 1's section map labels from y 298, its waveform row ending at
# y 584. Re-measure when the deck layout changes.
save(crop(load("memory"),(0,296,1200,584),2),"memory-cues")
# Cue panels: both decks with their slide-out cue panels open (hot-cue pads only), 2x. Window coordinates measured
# from the harness shot: deck 1's section map from y 296 to deck 2's bottom at 900. Re-measure when the deck layout changes.
save(crop(load("cue-pane"),(0,296,1200,900),2),"cue-pane")
# Hot-cue tab: deck 1's right edge with the tab closed, then the same spot with the pane slid out, stacked, 2x.
# Window box (750,380)-(1200,580) measured from the harness shot; re-measure when the deck layout changes.
t=crop(load("cue-tab"),(750,380,1200,580),2); o=crop(load("cue-pane"),(750,380,1200,580),2)
c=Image.new("RGB",(t.width,t.height*2+12),BG); c.paste(t,(0,0)); c.paste(o,(0,t.height+12))
save(c,"cue-tab")
# Stem down greys its band: deck 1's disc and stem chips with every stem up, then with SHIFT + LOW turned to silence
# (drums down: the bass glow goes grey), 2x. Window coordinates measured from the harness shot: deck 1's disc from
# x 12, y 388 to the chips' bottom at y 560. Re-measure when the deck layout changes.
a=crop(load("stem-bands-up"),(12,388,168,560),2); b=crop(load("stem-bands-down"),(12,388,168,560),2)
c=Image.new("RGB",(a.width*2+12,a.height),BG); c.paste(a,(0,0)); c.paste(b,(a.width+12,0))
save(c,"stem-band-down")
# Vocal clash: both decks' waveform rows and the badge between them, a clash 2 bars ahead hatched red on both, 2x.
# Window coordinates measured from the harness shot: deck 1's waveform row from y 365 to deck 2's bottom at 900.
save(crop(load("clash-soon"),(0,365,1200,900),2),"vocal-clash")
# The badge's three faces, stacked: counting down (8 bars), clashing now, no vocal map. Window coordinates: the badge
# sits at x 856-1084, y 587-613 in the strip between the decks. Re-measure when the layout changes.
bs=[crop(load(n),(850,583,1090,617),2) for n in ("clash-ahead","clash-now","clash-unknown")]
c=Image.new("RGB",(bs[0].width,sum(b.height for b in bs)+16),BG)
for i,b in enumerate(bs): c.paste(b,(0,i*(b.height+8)))
save(c,"vocal-clash-badges")
# Star ratings: the Track List's Track to Rating columns, rows 1-4; the second row (rated 3) shows an armed 5-star change.
save(crop(load("rating-confirm"),(390,44,1200,176),2),"rating-confirm")
# Import from rekordbox: the modal in its Finished state (summary chips, the songs not in the music folder), 2x. Window
# coordinates measured from the harness shot: the panel runs x 301-899, y 316-584. Re-measure when the modal changes.
save(crop(load("rekordbox-import"),(290,305,910,595),2),"rekordbox-import")
# Track List strip with the analyse button part-way through a run (ring, stop square, count), 2x
save(crop(load("tracklist-analyse"),(0,36,340,59),2),"tracklist-analyse")
# Section colours on the main waveform: deck 1's minimap and waveform row, 2x. Window coordinates measured from the
# harness shot: deck 1's minimap labels from y 296, the waveform row ending at y 584. Re-measure when the deck layout changes.
save(crop(load("waveform-sections"),(0,296,1200,584),2),"waveform-sections")
