"""Crops and encodes the raw harness captures into the site's assets.

Usage: encode.py WORKDIR SITE_ASSETS_DIR PICTURES_DIR. Needs ffmpeg and Pillow (python3-pil) and the Noto Sans font.
For each animation writes NAME.mp4 (libx264, yuv420p, even size, +faststart), NAME.webp (animated fallback),
NAME-still.webp (reduced-motion still; decks uses NAME-poster.webp). Also the theme stills and the other pictures.
Shots the README shows too are copied to PICTURES_DIR; vocal-clash and record-mix come from there (DocScreenshots makes them).
Every scenario must prove its state changes: first/last (and any-frame) pixel difference is checked and the
run fails when frames are identical. Budgets (same as site/check.py): MP4 300 KB, animated WebP 400 KB, still 120 KB."""
import os, shutil, subprocess, sys, tempfile
from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageStat
W=os.path.abspath(sys.argv[1]); R=f"{W}/raw"; OUT=os.path.abspath(sys.argv[2]); PICS=os.path.abspath(sys.argv[3])
KB=1024; B_MP4, B_ANIM, B_STILL = 300*KB, 400*KB, 120*KB
F="/usr/share/fonts/truetype/noto/NotoSans-Bold.ttf"
if not os.path.exists(F): F="/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
report=[]; failed=[]
def have(*names): return all(os.path.exists(f"{R}/{n}.png") for n in names)  # a subset run renders only some scenarios
def load(n): return Image.open(f"{R}/{n}.png").convert("RGB")
def crop(im, box, size):  # box in image pixels, then resized to size
    return im.crop(box).resize(size, Image.LANCZOS)
def diff(a,b):
    """Percent of pixels that differ visibly (>24 in some channel): small UI changes such as a chip going hollow count."""
    d=ImageChops.difference(a,b).convert("L").point(lambda v:255 if v>24 else 0)
    return 100*d.histogram()[255]/(a.width*a.height)
def size(p): return os.path.getsize(p)
def save_still(im, name, q=85):
    p=f"{OUT}/{name}.webp"
    for qq in (q,75,65,55):
        im.save(p,"WEBP",quality=qq,method=6)
        if size(p)<=B_STILL: break
    return p
def save_webp(frames, durs, name):
    p=f"{OUT}/{name}.webp"
    for q in (80,70,60,50,40):
        frames[0].save(p,"WEBP",save_all=True,append_images=frames[1:],duration=durs,loop=0,quality=q,method=6)
        if size(p)<=B_ANIM: break
    return p
def save_mp4(frames, durs, name, fps):
    p=f"{OUT}/{name}.mp4"
    with tempfile.TemporaryDirectory() as t:
        lines=[]
        for i,(f,d) in enumerate(zip(frames,durs)):
            fp=f"{t}/{i:04d}.png"; f.save(fp); lines+= [f"file '{fp}'", f"duration {d/1000:.4f}"]
        lines.append(f"file '{t}/{len(frames)-1:04d}.png'")  # concat demuxer drops the last duration without it
        open(f"{t}/l.txt","w").write("\n".join(lines))
        for crf in (30,33,36,39):
            subprocess.run(["ffmpeg","-nostdin","-loglevel","error","-y","-f","concat","-safe","0","-i",f"{t}/l.txt",
                "-vf",f"fps={fps},scale=trunc(iw/2)*2:trunc(ih/2)*2,format=yuv420p","-c:v","libx264","-crf",str(crf),
                "-preset","veryslow","-movflags","+faststart","-an",p],check=True)
            if size(p)<=B_MP4: break
    return p
def nframes_mp4(p):
    o=subprocess.run(["ffprobe","-v","error","-count_frames","-select_streams","v","-show_entries","stream=nb_read_frames","-of","csv=p=0",p],capture_output=True,text=True).stdout
    return int(o.strip().rstrip(','))
def proof(name, frames, loops=False):
    first=diff(frames[0],frames[-1]); anyd=max(diff(frames[0],f) for f in frames)
    ok=anyd>0.05 and (loops or first>0.05)
    if not ok: failed.append(f"{name}: frames do not change (first/last {first:.2f}, max {anyd:.2f})")
    return first,anyd
def chain_drawn(takes):
    """Of two takes of a sequence, the one whose every frame has the locked chain's green disc (see scenarios.py)."""
    def green(n):
        r,g,b=load(n).getpixel((387,600)); return g>150 and r<120
    for t in takes:
        if have(*t) and all(green(n) for n in t): return t
    if have(*takes[0]): failed.append(f"{takes[0][0]}: the chain is not closed in every frame of either take")
    return takes[0]
def anim(name, raw, box, out, holds, still_idx, still_name=None, mp4=True, fps=20, loops=False, webp_w=None, captions=None):
    """raw: raw frame names; holds: ms per frame; still_idx: frame used for the still; box crop in 1x px."""
    if not have(*raw): return None  # scenario not rendered in this run
    frames=[crop(load(r),box,out) for r in raw]
    if captions:
        for f,c in zip(frames,captions): label(f,c,(14,14),17)
    f,a=proof(name,frames,loops)
    row=dict(name=name,frames=len(frames),first_last=round(f,2),max_change=round(a,2))
    wf=frames if not webp_w else [f.resize((webp_w,round(f.height*webp_w/f.width)),Image.LANCZOS) for f in frames]
    row["webp"]=save_webp(wf,holds,name)
    if mp4:
        row["mp4"]=save_mp4(frames,holds,name,fps); row["mp4_frames"]=nframes_mp4(row["mp4"])
    row["still"]=save_still(frames[still_idx], still_name or f"{name}-still")
    report.append(row)
    return frames

# decks: one bar, 24 frames at 11 fps, poster = first frame
anim("decks",[f"decks-{i:02d}" for i in range(24)],(0,203,1200,900),(720,418),[91]*24,0,"decks-poster",fps=11,loops=True,webp_w=560)
# search: m, c, e, m typed; still = the narrowed list. WebP only (no MP4). The search window from its deck slots down.
anim("search",[f"search-{i:02d}" for i in range(5)],(50,62,1150,514),(720,296),[600,600,600,600,1800],4,mp4=False)
# stems: pairs of settled frames per state: all on, VOX off, VOX+DRMS off, VOX off (DRMS back), all on again
anim("stems",chain_drawn([[f"stems-{i+k:02d}" for i in (0,2,4,6,8)] for k in (0,1)]),(0,330,1200,625),(960,236),[1300]*5,1,loops=True)
# backspin: 34 frames at 20 fps, last held 0.9 s
anim("backspin",[f"backspin-{i:02d}" for i in range(34)],(0,330,1200,625),(960,236),[50]*33+[950],0,webp_w=720)
# tryon: 11 themes; WebP only; still = The Birthday Massacre
anim("tryon",[f"tryon-{i:02d}" for i in range(11)],(0,0,1200,900),(640,480),[900]*11,6,mp4=False)

# theme stills: 2x capture, the area under the Track List, 1440x852
names={"The_Birthday_Massacre":"the-birthday-massacre","Classic":"classic","Aphex_Twin":"aphex-twin",
       "Type_O_Negative":"type-o-negative","The_Prodigy":"the-prodigy","Serato":"serato"}
imgs=[]
for raw,slug in names.items():
    if not have(f"theme-{raw}"): continue
    im=crop(load(f"theme-{raw}"),(0,380,2400,1800),(1440,852)); imgs.append(im)
    p=save_still(im,f"theme-{slug}"); report.append(dict(name=f"theme-{slug}",still=p))
for im in imgs[1:]:
    if diff(imgs[0],im)<0.5: failed.append("theme stills are identical to the first")

def label(im, text, xy, sz):
    d=ImageDraw.Draw(im); f=ImageFont.truetype(F,sz); x,y=xy; l,t,r,b=d.textbbox((x,y),text,font=f); pad=int(sz*.45)
    d.rounded_rectangle((l-pad,t-pad,r+pad,b+pad),radius=pad,fill=(0,0,0)); d.text((x,y),text,font=f,fill=(255,255,255))
# stemeq: Shift held, HI (vocals) then LOW (drums) turned down and back up; the chips under the disc fade with each level.
# The app shows no knob, so each frame carries a caption naming the control and the stem.
cap=["All three stems at full level"]*2+["SHIFT + HI: vocals fading out"]*5+["Vocals out"]+["SHIFT + HI: vocals back in"]*5+["SHIFT + LOW: drums fading out"]*5+["Drums out"]+["SHIFT + LOW: drums back in"]*5+["All three stems back"]
anim("stemeq",chain_drawn([[f"stemeq-{i:02d}{b}" for i in range(25)] for b in "ab"]),(0,330,760,625),(720,280),[900]*2+[260]*5+[900]+[260]*5+[260]*5+[900]+[260]*5+[1200],1,loops=True,captions=cap)
if have("waveform-3band"):
  a=load("waveform-3band").crop((0,590,2400,1170)); p=save_still(a.resize((1000,round(1000*a.height/a.width)),Image.LANCZOS),"waveform-3band"); report.append(dict(name="waveform-3band",still=p))
if have("searchrow"):
  r=load("searchrow").crop((564,428,2280,724)); p=save_still(r.resize((760,round(760*r.height/r.width)),Image.LANCZOS),"row-actions"); report.append(dict(name="row-actions",still=p))
if have("magnet"):
  m=load("magnet").crop((0,1236,2580,2700)); p=save_still(m.resize((760,round(760*m.height/m.width)),Image.LANCZOS),"magnet-snap"); report.append(dict(name="magnet-snap",still=p))
# the whole guide: board plus the side panel from its title down (2400x1500 -> 1000x625)
if have("faceplate"):
  fp=load("faceplate").crop((0,0,2400,1500)); p=save_still(fp.resize((1000,625),Image.LANCZOS),"sholto-faceplate"); report.append(dict(name="sholto-faceplate",still=p))

# assistant: 20 s of the decks at 10 fps, MP4 only (as a WebP it would be far over budget). Poster = the first frame; the
# still for reduced motion and the README's picture (assistant-picture.js) = the end, taken at 2x.
raw=[f"assistant-{i:03d}" for i in range(200)]
if have(*raw,"assistant-2x"):
    fr=[crop(load(r),(0,298,860,900),(720,504)) for r in raw]; fl,mx=proof("assistant",fr)
    mp4=save_mp4(fr,[100]*200,"assistant",10); save_still(fr[0],"assistant-poster")
    report.append(dict(name="assistant",frames=200,first_last=round(fl,2),max_change=round(mx,2),mp4=mp4,mp4_frames=nframes_mp4(mp4),
        still=save_still(crop(load("assistant-2x"),(0,596,1720,1800),(1440,1008)),"assistant-still")))

# the README's pictures of the same shots, and the site's copies of two docs pictures
for asset,pic in (("theme-the-birthday-massacre","sholto-hero"),("magnet-snap","magnet-snap"),("waveform-3band","waveform-3band"),("stemeq","stem-eq")):
    shutil.copyfile(f"{OUT}/{asset}.webp",f"{PICS}/{pic}.webp")
shutil.copyfile(f"{PICS}/record-mix.webp",f"{OUT}/record-mix.webp")
vc=Image.open(f"{PICS}/vocal-clash.webp").convert("RGB")
report.append(dict(name="vocal-clash",still=save_still(vc.resize((1000,round(1000*vc.height/vc.width)),Image.LANCZOS),"vocal-clash")))

print(f"{'asset':18}{'frames':>7}{'mp4 fr':>7}{'MP4 KB':>8}{'WebP KB':>9}{'still KB':>9}  first/last  max")
for r in report:
    k=lambda key: f"{size(r[key])/KB:.0f}" if key in r else "-"
    print(f"{r['name']:18}{r.get('frames','-'):>7}{r.get('mp4_frames','-'):>7}{k('mp4'):>8}{k('webp'):>9}{k('still'):>9}  {r.get('first_last','-')}  {r.get('max_change','-')}")
    for key,b in (("mp4",B_MP4),("webp",B_ANIM),("still",B_STILL)):
        if key in r and size(r[key])>b: failed.append(f"{r['name']} {key} over budget: {size(r[key])//KB} KB")
if failed:
    print("FAILED:"); [print(" ",f) for f in failed]; sys.exit(1)
