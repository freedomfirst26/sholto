/* The "Talk your set into shape" demo (index.html, section #set-lists): a chat beside Sholto's set list, drawn on a canvas.
   All songs and artists are made up. It plays only while on screen; reduced motion shows one still, the finished order. */
(function(){
  var root = document.querySelector('#set-lists .duo');
  if (!root) return;

  /* ---------- the app's colours (The Birthday Massacre theme) ---------- */
  const C = {bg:'#0B0412', deep:'#07020A', board:'#150827', wave:'#111', low:'#134CD7', mid:'#FE992A', lowmid:'#A95B1D', high:'#F3E9E2',
    ok:'#3DDC84', play:'#12E51E', join:'#FF3D9F', deck2:'#FFA8D6', gap:'#8A6FA8', muted:'#9A84A0', bright:'#F4EBF1', border:'#401E5A'};
  const KIND = {INTRO:'#18B5A0', DROP:'#FF3B2F', BREAK:'#A24DF5', BUILD:'#FFD60A', OUTRO:'#7E9A82'};
  const KEYS = {'8A':'#C92222', '9A':'#C46F1E', '10A':'#B9B91C'};

  /* ---------- the songs: in/out are the bars a join uses, then the length of each section in bars ---------- */
  const ORDER = ['INTRO','DROP','BREAK','BUILD','DROP','OUTRO'];
  function song(title, artist, key, bpm, time, inBar, outBar, lengths){
    let bars = 0;
    const secs = lengths.map((l,i) => { const s = {n:ORDER[i], l, b:bars}; bars += l; return s; });
    return {title, artist, key, bpm, time, in:inBar, out:outBar, secs, bars};
  }
  const PRESSURE = song('Pressure Systems','Delta Fold','8A',124,'5:42',0,152,[32,48,16,8,48,32]);
  const LOWTIDE = song('Low Tide','Lumen Society','8A',124.5,'6:05',16,152,[48,32,24,8,40,40]);
  const GLASS = song('Glass Harbour','Oblique Strategy','9A',125,'5:51',0,152,[16,48,32,8,48,32]);
  const FERRY = song('Night Ferry','Aurelia Vance','9A',126,'6:20',16,160,[40,48,24,8,40,40]);
  const PAPER = song('Paper Satellites','Faultline Radio','10A',126,'5:36',16,144,[32,40,24,8,40,32]);
  const COPPER = song('Copper Wire','Iris Kade','10A',127,'6:11',16,152,[32,48,24,8,40,32]);
  const JOIN_BARS = 16, SECONDS_PER_BAR = 60/124*4;

  /* ---------- small helpers ---------- */
  const TAU = Math.PI*2;
  const clamp = (v,a,b) => v<a ? a : v>b ? b : v;
  const ease = x => 1 - Math.pow(1-clamp(x,0,1), 3);
  const hash = n => { const s = Math.sin(n*127.1+11.7)*43758.5453; return s-Math.floor(s); };
  const secAt = (tr,bar) => tr.secs.find(s => bar>=s.b && bar<s.b+s.l) || null;
  const font = (g,size,weight) => { g.font = weight+' '+size+'px "IBM Plex Sans",sans-serif'; };
  function text(g,t,x,y,size,weight,colour,align){
    font(g,size,weight); g.fillStyle = colour; g.textAlign = align||'left'; g.textBaseline = 'middle'; g.fillText(t,x,y);
  }
  function circle(g,x,y,r){ g.beginPath(); g.arc(x,y,r,0,TAU); }
  function box(g,x,y,w,h,r){ g.beginPath(); g.roundRect(x,y,w,h,r); }
  function keyChip(g,tr,x,y,w,h,size){ g.fillStyle = KEYS[tr.key]; box(g,x,y,w,h,3); g.fill(); text(g,tr.key,x+w/2,y+h/2+.5,size,700,'#fff','center'); }
  function clock(g,x,y,r,colour){
    g.strokeStyle = colour; g.lineWidth = 1.6; circle(g,x,y,r);
    g.moveTo(x,y-r*.6); g.lineTo(x,y); g.lineTo(x+r*.5,y); g.stroke();
  }

  /* ---------- waveforms ---------- */
  // Bass, mids and highs (0..1) at fraction f of a bar, by kind of section.
  function amps(kind,bar,f){
    const beat = f*4, p = beat%1, bi = Math.floor(beat), half = (beat*2)%1;
    if (kind==='DROP') return [
      p<.42 ? Math.pow(1-p/.42,.8) : p>.5&&p<.9 ? .7+.1*hash(bar%4*7+bi) : .2,
      p<.4 ? .55*(1-p) : p>.5&&p<.75 ? .62 : .3,
      .16+(p>.48&&p<.6 ? .34 : 0)+(p<.08 ? .3 : 0)];
    if (kind==='BREAK') return [.34, .62+.12*Math.sin((bar+f)*1.57)+(bi%2 ? .05 : -.04), .17+.05*Math.sin((bar%4+f)*1.57)];
    if (kind==='BUILD'){ const r = (bar%8+f)/8; return [.36*(p<.4 ? 1 : .6), .4+.38*r*(half<.6 ? 1 : .7), .14+.26*r]; }
    return [p<.34 ? .82*Math.pow(1-p/.34,.8) : .1, p>.5&&p<.7 ? .4 : .2, .1+(p>.48&&p<.58 ? .24 : 0)];
  }
  function column(g,x,mid,low,mids,high){
    const bar = (a,colour) => { const q = clamp(a,0,1)*mid*.95; g.fillStyle = colour; g.fillRect(x,mid-q,1,q*2); };
    bar(low,C.low); if (mids>low) bar(mids,C.mid); bar(Math.min(low,mids),C.lowmid); bar(high,C.high);
  }
  function sheet(w,h){ const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }

  // One bar of a deck's waveform, drawn once per kind and size.
  const tiles = new Map();
  function tile(kind,bar,ppb,h,dpr){
    const v = kind==='BUILD' ? bar%8 : bar%4, key = [kind,v,ppb,h.toFixed(1),dpr].join();
    if (tiles.has(key)) return tiles.get(key);
    if (tiles.size>200) tiles.clear();
    const w = Math.max(1,Math.round(ppb*dpr)), H = Math.max(1,Math.round(h*dpr)), c = sheet(w,H), g = c.getContext('2d');
    for (let x=0;x<w;x++){
      const [low,mids,high] = amps(kind,v,(x+.5)/w);
      column(g,x,H/2,low*(.84+.3*hash(x*1.7+v*91)),mids*(.86+.26*hash(x*3.1+v*17)),high*(.8+.5*hash(x*2.3+v)));
    }
    tiles.set(key,c);
    return c;
  }
  // A whole song drawn small: one even band per section, as the set list draws it.
  const LEVELS = {INTRO:[.42,.24,.17], DROP:[.92,.42,.32], BREAK:[.24,.52,.1], BUILD:[.46,.3,.22], OUTRO:[.44,.24,.17]};
  const wholes = new Map();
  function whole(tr,w,h,dpr){
    const W = Math.max(1,Math.round(w*dpr)), H = Math.max(2,Math.round(h*dpr)), key = tr.title+W+'x'+H;
    if (wholes.has(key)) return wholes.get(key);
    if (wholes.size>160) wholes.clear();
    const c = sheet(W,H), g = c.getContext('2d');
    for (let x=0;x<W;x++){
      const l = LEVELS[secAt(tr,(x+.5)/W*tr.bars).n], j = .84+.22*hash(x*1.3+tr.bpm);
      column(g,x,H/2,l[0]*j,l[1]*(.85+.25*hash(x*2.9)),l[2]*(.8+.4*hash(x*4.7)));
    }
    wholes.set(key,c);
    return c;
  }

  /* ---------- the two decks ---------- */
  const STEMS = [['VOX','#34F06F'],['INST','#FF4E5E'],['DRMS','#3D8BFF']];
  function stemChips(g,x,y,s){
    const w = 26*s, h = 12*s;
    STEMS.forEach(([name,colour],i) => {
      const X = x+i*(w+5*s);
      g.beginPath(); g.moveTo(X+4,y); g.lineTo(X+w+4,y); g.lineTo(X+w,y+h); g.lineTo(X,y+h); g.closePath(); g.fillStyle = colour; g.fill();
      text(g,name,X+w/2+2,y+h/2+.5,8.5*s,700,'#000','center');
    });
  }
  function disc(g,x,y,r,bpm,frac,sec){
    g.fillStyle = C.bg; circle(g,x,y,r); g.fill();
    g.lineWidth = Math.max(2,r*.06); g.strokeStyle = '#23123A'; circle(g,x,y,r); g.stroke();
    g.strokeStyle = '#7BE35A'; g.beginPath(); g.arc(x,y,r,-Math.PI/2,-Math.PI/2+TAU*(1-frac)); g.stroke();
    g.lineWidth = 1; g.strokeStyle = '#2C1546'; [.84,.72].forEach(k => { circle(g,x,y,r*k); g.stroke(); });
    const shine = g.createLinearGradient(0,y-r*.55,0,y+r*.55);
    shine.addColorStop(0,'#4A4550'); shine.addColorStop(.4,C.deep); shine.addColorStop(.62,C.deep); shine.addColorStop(1,'#7A1F6A');
    g.fillStyle = shine; circle(g,x,y,r*.55); g.fill();
    const a = sec*3.49-2.2; g.strokeStyle = C.deck2; g.lineWidth = 2; g.beginPath();
    g.moveTo(x+Math.cos(a)*r*.62,y+Math.sin(a)*r*.62); g.lineTo(x+Math.cos(a)*r*.84,y+Math.sin(a)*r*.84); g.stroke();
    g.fillStyle = C.deep; g.fillRect(x-r*.5,y-r*.18,r,r*.36); text(g,bpm.toFixed(1),x,y+1,r*.36,700,'#fff','center');
  }
  function overview(g,d,y,w,h,dpr){
    const tr = d.track, ppb = w/tr.bars, top = y+15;
    g.fillStyle = C.deep; g.fillRect(0,y,w,h);
    tr.secs.forEach(s => {
      const x = s.b*ppb; g.fillStyle = KIND[s.n]; g.fillRect(x+.5,y+12,s.l*ppb-1,3);
      if (s.l*ppb>46) text(g,s.n+' '+s.l,x+3,y+6,9,500,C.bright);
    });
    g.drawImage(whole(tr,w,h-15,dpr),0,top,w,h-15);
    const px = clamp(d.pos,0,tr.bars)*ppb; g.fillStyle = 'rgba(7,2,10,.62)'; g.fillRect(0,top,px,h-15);
    const jx = d.line*ppb, jw = JOIN_BARS*ppb;
    g.fillStyle = 'rgba(255,61,159,.36)'; g.fillRect(jx,y+1,jw,h-2); g.strokeStyle = C.join; g.lineWidth = 1.75; g.strokeRect(jx+.9,y+1.9,jw-1.8,h-3.8);
    g.fillStyle = C.play; g.fillRect(px-1,y+4,2,h-4);
  }
  function deckWave(g,d,y,w,h,dpr,ppb){
    const tr = d.track, ph = w/2, x0 = ph-d.pos*ppb, small = w<480;
    g.save(); g.beginPath(); g.rect(0,y,w,h); g.clip(); g.fillStyle = C.wave; g.fillRect(0,y,w,h);
    const last = Math.min(Math.ceil((w-x0)/ppb),tr.bars);
    for (let i=Math.max(Math.floor(-x0/ppb),0);i<last;i++){
      const x = x0+i*ppb, kind = secAt(tr,i).n;
      g.drawImage(tile(kind,i,ppb,h-9,dpr),x,y+7,ppb+.4,h-9);
      g.fillStyle = KIND[kind]; g.fillRect(x,y,ppb+.5,5);
      g.fillStyle = i%4 ? 'rgba(255,255,255,.5)' : 'rgba(255,255,255,.9)'; g.fillRect(x-.75,y,1.5,h);
      g.fillStyle = 'rgba(255,255,255,.6)'; for (let b=1;b<4;b++) g.fillRect(x+b*ppb/4,y,1,5);
    }
    // the join: tinted from its first bar on
    const lx = x0+d.line*ppb;
    g.globalAlpha = .24; g.fillStyle = C.join; g.fillRect(Math.max(lx,0),y,w,h); g.globalAlpha = 1; g.fillRect(lx-1.5,y,3,h);
    // disc, title and key over a fade
    const shade = g.createLinearGradient(0,0,ph,0);
    shade.addColorStop(0,C.bg); shade.addColorStop(.42,'rgba(11,4,18,.86)'); shade.addColorStop(1,'rgba(11,4,18,0)');
    g.fillStyle = shade; g.fillRect(0,y,ph,h);
    const r = Math.max(1,Math.min(h*.34,small ? 28 : 44)), cx = r+(small ? 14 : 20), cy = y+h*.42, s = small ? .7 : .86;
    disc(g,cx,cy,r,d.bpm,clamp(d.pos/tr.bars,0,1),d.pos*SECONDS_PER_BAR);
    stemChips(g,cx-44*s-2,Math.min(cy+r+5,y+h-12*s-3),s);
    const tx = cx+r+(small ? 12 : 18), f = small ? 12.5 : 16;
    g.shadowColor = '#000'; g.shadowBlur = 6; text(g,tr.title,tx,cy-f*.75,f,700,C.bright);
    if (!small) text(g,tr.artist,tx,cy+f*.4,f*.78,500,C.muted);
    g.shadowBlur = 0; keyChip(g,tr,tx,cy+f*(small ? .15 : 1.05),f*1.75,f*1.05,f*.7);
    g.fillStyle = C.play; g.fillRect(ph-1.5,y,3,h); g.restore();
  }
  function decks(g,y,w,h,dpr,d1,d2,count){
    const small = w<480, m = small ? 28 : 32, strip = 24, wave = (h-m*2-strip)/2, ppb = small ? 72 : 112;
    overview(g,d1,y,w,m,dpr); deckWave(g,d1,y+m,w,wave,dpr,ppb);
    const cy = y+m+wave+strip/2, half = small ? 40 : 78;
    g.fillStyle = C.bg; g.fillRect(0,cy-strip/2,w,strip); g.fillStyle = C.border; g.fillRect(w/2-half,cy-1.5,half*2,3);
    g.fillStyle = C.ok; circle(g,w/2,cy,4.5); g.fill();
    if (count){
      g.fillStyle = C.deep; g.strokeStyle = C.join; g.lineWidth = 1.75; box(g,w-68,cy-10,58,20,6); g.fill(); g.stroke();
      clock(g,w-53,cy,5.5,C.join); text(g,count,w-31,cy+1,14,700,'#fff','center');
    }
    overview(g,d2,y+m+wave+strip,w,m,dpr); deckWave(g,d2,y+m*2+wave+strip,w,wave,dpr,ppb);
  }

  /* ---------- the set list ---------- */
  // A planned blend: two crossing lines in a ring, solid while it is being mixed.
  function joinIcon(g,x,y,r,solid){
    g.fillStyle = solid ? C.join : C.board; g.strokeStyle = C.join; g.lineWidth = Math.max(1.5,r*.16); circle(g,x,y,r); g.fill(); g.stroke();
    const q = r*.5, v = q*.72; g.strokeStyle = solid ? C.board : C.join; g.lineWidth = Math.max(1.6,r*.2); g.beginPath();
    g.moveTo(x-q,y-v); g.bezierCurveTo(x-q*.2,y-v*.5,x+q*.2,y+v*.5,x+q,y+v);
    g.moveTo(x-q,y+v); g.bezierCurveTo(x-q*.2,y+v*.5,x+q*.2,y-v*.5,x+q,y-v); g.stroke();
  }
  function pointer(g,x,y,s){
    g.save(); g.translate(x,y); g.scale(s,s); g.beginPath();
    [[0,0],[0,19],[4.6,14.8],[7.8,21.6],[10.8,20.2],[7.7,13.6],[13.6,13.2]].forEach(p => g.lineTo(p[0],p[1]));
    g.closePath(); g.fillStyle = '#fff'; g.strokeStyle = C.deep; g.lineWidth = 1.6; g.shadowColor = '#000'; g.shadowBlur = 6; g.fill(); g.shadowBlur = 0; g.stroke(); g.restore();
  }
  function boardHeader(g,w,head,s){
    const small = w<560, y = head/2;
    text(g,'Harbour Friday',16,y+1,small ? 14 : 16,700,C.bright);
    const pill = (x,label,icon) => {
      font(g,12.5,700); const pw = g.measureText(label).width+36;
      g.fillStyle = C.deep; g.strokeStyle = C.border; g.lineWidth = 1; box(g,x,y-11,pw,22,11); g.fill(); g.stroke();
      icon(x+13); text(g,label,x+25,y+1,12.5,700,C.bright); return x+pw+7;
    };
    const next = pill(small ? 122 : 150,String(s.count),x => { g.fillStyle = C.deck2; circle(g,x-1,y+3,2.6); g.fill(); g.fillRect(x+.6,y-5,1.4,8); });
    pill(next,s.joins.filter(j => j.plan>.5).length+'/'+(s.count-1),x => {
      g.strokeStyle = C.join; g.lineWidth = 1.5; [-6,-.5].forEach(d => { box(g,x+d,y-2.5,6.5,5,2.5); g.stroke(); });
    });
    const on = !!s.play, bw = small ? 38 : 50, bx = w-14-bw, cx = bx+bw/2;
    g.fillStyle = on ? C.join : C.board; g.strokeStyle = C.join; g.lineWidth = 1.5; box(g,bx,y-12,bw,24,5); g.fill(); g.stroke();
    g.fillStyle = on ? C.board : C.join;
    if (on) g.fillRect(cx-5,y-5,10,10);
    else { g.beginPath(); g.moveTo(cx-4,y-6); g.lineTo(cx+6,y); g.lineTo(cx-4,y+6); g.fill(); }
    return [cx,y];
  }
  // s: rows [{tr,slot,a,lift,inA,outA}], joins [{slot,plan,a,age}], n (rows shown), count, play {i,pos,count,mix} or null.
  function setBoard(g,w,head,rh,dpr,s){
    const small = w<560, H = head+rh*s.n, on = !!s.play;
    g.fillStyle = C.board; g.fillRect(0,0,w,H);
    const start = boardHeader(g,w,head,s);
    const rail = small ? 34 : 50, kx = small ? 54 : 84, tx = small ? kx+36 : kx+(w>640 ? 112 : 98), wx = small ? w*.6 : w*.5, ww = w-(small ? 12 : 54)-wx;
    for (let i=0;i<Math.round(s.n);i++){
      const ry = head+rh*i;
      if (i%2===0){ g.fillStyle = 'rgba(7,2,10,.3)'; g.fillRect(0,ry,w,rh); }
      g.fillStyle = 'rgba(64,30,90,.55)'; g.fillRect(0,ry,w,1);
    }
    g.save(); g.beginPath(); g.rect(0,head,w,H-head); g.clip();

    const drawRow = r => {
      const tr = r.tr, ry = head+rh*r.slot, cy = ry+rh/2, i = Math.round(r.slot), cur = on && i===s.play.i, done = on && i<s.play.i, alpha = r.a*(done ? .42 : 1);
      if (cur){ g.fillStyle = 'rgba(255,61,159,.24)'; g.fillRect(0,ry,w,rh); g.fillStyle = C.join; g.fillRect(0,ry,4,rh); }
      if (r.lift>0){
        g.globalAlpha = r.lift; g.shadowColor = '#000'; g.shadowBlur = 18; g.fillStyle = '#3A1450'; g.fillRect(0,ry,w,rh); g.shadowBlur = 0;
        g.strokeStyle = C.join; g.lineWidth = 1.5; g.strokeRect(.75,ry+.75,w-1.5,rh-1.5); g.globalAlpha = 1;
      }
      text(g,i+1,small ? 11 : 22,cy,12*clamp(rh/44,.8,1.1),700,cur||r.lift>.5 ? C.bright : C.muted,'center');
      g.save(); g.globalAlpha = alpha; keyChip(g,tr,kx,cy-9,30,18,11);
      const two = rh>50; text(g,tr.title,tx,cy-(two ? 8 : 0),small ? 13 : 14.5,700,C.bright);
      if (two) text(g,tr.artist,tx,cy+10,small ? 11 : 12,500,C.muted);
      if (!small){ text(g,tr.bpm.toFixed(1),kx+42,cy+.5,14,700,C.join); text(g,tr.time,w-14,cy+.5,12,500,C.muted,'right'); }
      const wh = Math.min(rh-8,56), wy = cy-wh/2, b = ww/tr.bars;
      g.beginPath(); g.rect(wx,wy,ww,wh); g.clip();
      tr.secs.forEach(q => { g.fillStyle = KIND[q.n]; g.fillRect(wx+q.b*b+.5,wy,q.l*b-1,3); });
      g.drawImage(whole(tr,ww,Math.round((wh-4)/8)*8,dpr),wx,wy+4,ww,wh-4);
      // a planned join: its bars in pink, the part that will not be heard darkened
      const part = (k,darkX,darkW,at,edge) => {
        if (k<=0) return;
        g.globalAlpha = alpha*k; g.fillStyle = 'rgba(16,7,30,.68)'; g.fillRect(darkX,wy,darkW,wh);
        g.fillStyle = 'rgba(255,61,159,.42)'; g.fillRect(wx+at*b,wy,JOIN_BARS*b,wh); g.fillStyle = C.join; g.fillRect(edge,wy,2,wh);
      };
      const end = wx+(tr.out+JOIN_BARS)*b;
      part(r.inA,wx,tr.in*b,tr.in,wx+tr.in*b); part(r.outA,end,ww,tr.out,end-2); g.globalAlpha = alpha;
      if (cur){ g.fillStyle = 'rgba(16,7,30,.55)'; g.fillRect(wx,wy,s.play.pos*b,wh); g.fillStyle = C.play; g.fillRect(wx+s.play.pos*b-1,wy,2.5,wh); }
      g.restore();
    };
    const drawJoin = j => {
      if (j.a<=0) return;
      const jy = head+rh*(j.slot+1), r = clamp(rh*.26,8,12); g.globalAlpha = j.a;
      if (on && s.play.i===j.slot && s.play.count){          // counting down to it
        const cw = small ? 34 : 48, ch = small ? 18 : 22;
        g.fillStyle = C.board; g.strokeStyle = C.join; g.lineWidth = 2; box(g,rail-cw/2,jy-ch/2,cw,ch,ch/2); g.fill(); g.stroke();
        clock(g,rail-cw*.22,jy,small ? 4.5 : 5.5,C.join); text(g,s.play.count,rail+cw*.2,jy+1,small ? 12 : 13,700,'#fff','center');
      } else if (on && j.slot<s.play.i){                     // played
        g.fillStyle = C.board; g.strokeStyle = C.ok; g.lineWidth = 1.8; circle(g,rail,jy,r); g.fill(); g.stroke();
        g.beginPath(); g.moveTo(rail-r*.4,jy); g.lineTo(rail-r*.1,jy+r*.32); g.lineTo(rail+r*.45,jy-r*.32); g.stroke();
      } else {
        if (j.plan<1){                                       // not planned yet: a dashed ring
          g.fillStyle = C.board; g.strokeStyle = C.gap; g.lineWidth = 1.6; g.setLineDash([3.4,3]); circle(g,rail,jy,r*.86); g.fill(); g.stroke(); g.setLineDash([]);
        }
        if (j.plan>0){
          const flash = clamp(1-j.age/1.2,0,1);
          if (flash>0){ g.globalAlpha = j.a*flash*.45; g.fillStyle = C.join; circle(g,rail,jy,r*(1.1+1.2*(1-flash))); g.fill(); }
          g.globalAlpha = j.a*j.plan; joinIcon(g,rail,jy,r*(.6+.4*j.plan),on && s.play.i===j.slot && s.play.mix);
        }
      }
      g.globalAlpha = 1;
    };
    s.rows.filter(r => !(r.lift>0)).forEach(drawRow); s.joins.forEach(drawJoin); s.rows.filter(r => r.lift>0).forEach(drawRow);
    g.restore();
    return {start, grip: slot => [small ? 20 : 34, head+rh*(slot+.5)]};
  }

  /* ---------- the story, in seconds ---------- */
  const SORT = 3.4, PLAN = 4.4, GRAB = 8.1, DROP = 9.2, REDO = 13, ADD = 23.2, PLAN2 = 24, START = 27, DECKS = 27.3, GO = 28.4, NEAR = 30, LINE = 32, MIX = 6.4, LEN = 41;
  const STILL = 6.5;            // reduced motion: the finished order, with the request and its answer
  // The set's order from each moment on, and when each of its joins was planned (none in the first).
  const STEPS = [
    {at:-99, order:[FERRY,LOWTIDE,PAPER,GLASS,PRESSURE], planned:[]},
    {at:SORT, order:[PRESSURE,LOWTIDE,GLASS,FERRY,PAPER], planned:[PLAN,PLAN+.15,PLAN+.3,PLAN+.45]},
    {at:DROP-.45, order:[LOWTIDE,PRESSURE,GLASS,FERRY,PAPER], planned:[REDO,REDO+.15,PLAN,PLAN]},
    {at:ADD, order:[LOWTIDE,PRESSURE,GLASS,FERRY,COPPER,PAPER], planned:[REDO,REDO,PLAN,PLAN2,PLAN2+.15]}
  ];
  // When each chat message shows; the DJ's own lines are typed first, from..to.
  const SHOWN = [-1,-1,1.8,5.3,12,13.6,17.3,19,22.3,24.4], ASKS = [2,4,6,8];
  const TYPED = {2:[-9,-8], 4:[10.2,11.7], 6:[15,17], 8:[21.4,22]};
  // Pulses along the wire: [when, 1 = to Sholto, -1 = back].
  const PULSES = [[2,1],[2.8,-1],[12.2,1],[12.7,-1],[17.5,1],[18.3,-1],[22.5,1],[23.9,-1]];

  const one = q => root.querySelector(q);
  const messages = Array.from(root.querySelectorAll('.msg')), lines = messages.map(m => m.textContent.trim());
  const typing = one('.typing'), dots = one('.dots'), pick = one('.pick'), pulse = one('.wire i'), hands = one('.hands'), knobs = root.querySelectorAll('.knob');
  const caption = one('.foot span'), captions = [caption.textContent, 'The fades are yours.'];
  const setText = (e,t) => { if (e.textContent!==t) e.textContent = t; };

  function chat(t){
    const ending = t>LEN-.5, playing = t>=GO-.3 && !ending;
    messages.forEach((m,i) => m.classList.toggle('on', i<2 || (t>=SHOWN[i] && !ending)));
    const now = ending ? 2 : ASKS.find(i => t>=TYPED[i][0] && t<SHOWN[i]);
    if (now==null) setText(typing,'');
    else { const [from,to] = TYPED[now], n = ending ? 1 : clamp((t-from)/(to-from),0,1); setText(typing,lines[now].slice(0,Math.ceil(lines[now].length*n))); }
    dots.classList.toggle('on', ASKS.some(i => t>=SHOWN[i]+.2 && t<SHOWN[i+1]));
    pick.classList.toggle('got', t>=SHOWN[8]);
    const sent = PULSES.find(p => t>=p[0] && t<p[0]+.5);
    pulse.style.opacity = sent ? 1 : 0;
    if (sent){
      const stacked = innerWidth<=900; let p = (t-sent[0])/.5;      // stacked: the set list is above the chat
      if ((sent[1]<0)!==stacked) p = 1-p;
      pulse.style.left = stacked ? '' : p*100+'%'; pulse.style.top = stacked ? p*100+'%' : '';
    }
    hands.classList.toggle('on', playing);
    setText(caption, captions[playing ? 1 : 0]);
    const x = clamp((t-LINE)/MIX,0,1), up = v => (92-84*v)+'%', part = v => ease(v*.7)/ease(.7);
    knobs[0].style.top = up(1-part(Math.max(0,(x-.5)/.5))); knobs[1].style.top = up(part(Math.min(1,x/.5)));
  }

  function draw(g,w,h,dpr,t){
    const small = w<560, head = small ? 38 : 44;
    if (t>LEN-.5) t = 0;
    let e = 0; while (e<3 && t>=STEPS[e+1].at) e++;
    const step = STEPS[e], order = step.order, prev = e ? STEPS[e-1].order : order, moved = ease((t-step.at)/(e===2 ? .35 : .7));
    const n = 5+(e===3 ? moved : 0), k = ease((t-DECKS)/.8), low = small ? 27 : 32, rh = ((h-head)/n)*(1-k)+low*k;
    const joins = order.slice(1).map((_,i) => {
      const at = step.planned[i], same = e && prev[i]===order[i] && prev[i+1]===order[i+1];
      return {slot:i, a:same||!e ? 1 : ease((t-step.at-.45)/.3), plan:at==null ? 0 : ease((t-at)/.35), age:at==null ? 9 : t-at};
    });
    const dragged = ease((t-GRAB-.1)/.9);
    const rows = order.map((tr,i) => {
      const was = prev.indexOf(tr); let slot = was<0 ? i : was+(i-was)*moved, lift = 0;
      if (tr===LOWTIDE && t>=GRAB-.1 && t<DROP+.25){ slot = 1-dragged; lift = t<DROP ? ease((t-GRAB+.1)/.15) : 1-ease((t-DROP)/.25); }
      return {tr, slot, lift, a:was<0 ? moved : 1, inA:i ? joins[i-1].plan*joins[i-1].a : 0, outA:i<order.length-1 ? joins[i].plan*joins[i].a : 0};
    });
    // Playing, speeded up: wind to 4 bars before the join, two bars a second to it, then the blend.
    const out = LOWTIDE.out;
    const pos = t<GO ? 0 : t<NEAR ? (out-4)*ease((t-GO)/(NEAR-GO)) : t<LINE ? out-4+4*(t-NEAR)/(LINE-NEAR) : out+JOIN_BARS*(t-LINE)/MIX;
    const left = Math.ceil(out-pos-.001), current = pos>=out+JOIN_BARS ? 1 : 0, count = t>=NEAR && left>0 ? String(left) : null, top = head+low*6+4;
    g.fillStyle = C.board; g.fillRect(0,0,w,h);
    if (k>0) decks(g,top+(1-k)*40,w,h-top,dpr,
      {track:LOWTIDE, bpm:LOWTIDE.bpm, pos:Math.min(pos,LOWTIDE.bars), line:out}, {track:PRESSURE, bpm:LOWTIDE.bpm, pos:Math.max(0,pos-out), line:0}, count);
    const board = setBoard(g,w,head,rh,dpr,{rows, joins, n, count:order.length,
      play:t>=START+.15 ? {i:current, pos:current ? pos-out : pos, count, mix:pos>=out} : null});
    // the DJ's own pointer: moves a song, presses START
    const rest = [w*.42,h*.7], glide = (from,to,p) => [from[0]+(to[0]-from[0])*p, from[1]+(to[1]-from[1])*p];
    let at = null, alpha = 0;
    if (t>=7.1 && t<DROP+.9){ at = t<GRAB ? glide(rest,board.grip(1),ease((t-7.1)/.9)) : board.grip(1-dragged); alpha = Math.min(ease((t-7.1)/.3),1-ease((t-DROP-.4)/.4)); }
    else if (t>=26 && t<START+.8){ at = glide(rest,board.start,ease((t-26)/.85)); alpha = Math.min(ease((t-26)/.3),1-ease((t-START-.3)/.4)); }
    if (at){
      const down = (t>=GRAB && t<DROP) || (t>=START-.05 && t<START+.25); g.globalAlpha = alpha;
      if (down){ g.fillStyle = 'rgba(255,255,255,.28)'; circle(g,at[0]+2,at[1]+2,15); g.fill(); }
      pointer(g,at[0],at[1],down ? 1.05 : 1.2); g.globalAlpha = 1;
    }
  }

  /* ---------- the clock: runs only while the demo is on screen, and picks up where it stopped ---------- */
  const canvas = one('canvas'), g = canvas.getContext('2d');
  const still = matchMedia('(prefers-reduced-motion: reduce)').matches || !('IntersectionObserver' in window);
  let w = 0, h = 0, dpr = 1, t = still ? STILL : 0, visible = false, running = false, last = null;
  function size(){
    const b = canvas.getBoundingClientRect(); dpr = Math.min(2,window.devicePixelRatio||1); w = b.width; h = b.height;
    canvas.width = Math.round(w*dpr); canvas.height = Math.round(h*dpr);
  }
  function paint(){ if (!w || !h) return; g.setTransform(dpr,0,0,dpr,0,0); g.globalAlpha = 1; g.clearRect(0,0,w,h); draw(g,w,h,dpr,t); chat(t); }
  function frame(now){
    if (!visible){ running = false; last = null; return; }
    requestAnimationFrame(frame);
    if (last!=null && now-last<24) return;
    if (last!=null) t = (t+Math.min(now-last,250)/1000)%LEN;
    last = now; paint();
  }
  if ('ResizeObserver' in window) new ResizeObserver(() => { size(); paint(); }).observe(canvas);
  size(); paint();
  if (document.fonts) document.fonts.ready.then(paint);
  if (!still) new IntersectionObserver(es => {
    const v = es[es.length-1].isIntersecting; if (v===visible) return;
    visible = v; root.classList.toggle('run',v); if (v && !running){ running = true; requestAnimationFrame(frame); }
  },{threshold:.15}).observe(root);
})();
