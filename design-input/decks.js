// Draws Sholto's decks and set list (The Birthday Massacre theme) for the mockup. Shipped version: recordings of the real app.
const C={bg:'#0B0412',wave:'#111',low:'#134CD7',mid:'#FE992A',lowmid:'#A95B1D',high:'#F3E9E2',ok:'#3DDC84',play:'#12E51E',join:'#FF3D9F',teal:'#2BD9C9',muted:'#9A84A0',bright:'#F4EBF1',border:'#401E5A'};
const KIND={INTRO:'#18B5A0',DROP:'#FF3B2F',BREAK:'#A24DF5',BUILD:'#FFD60A',OUTRO:'#7E9A82'};
const mk=(title,artist,key,keyc,bpm,time,ins,out,...l)=>{let b=0;const n=['INTRO','DROP','BREAK','BUILD','DROP','OUTRO'];const secs=l.map((x,i)=>{const s={n:n[i],l:x,b};b+=x;return s});return{title,artist,key,keyc,bpm,time,in:ins,out,secs,bars:b}};
const S=[
 mk('Pressure Systems','Delta Fold','8A','#C92222',124,'5:42',0,152,32,48,16,8,48,32),
 mk('Low Tide','Lumen Society','8A','#C92222',124.5,'6:05',16,152,48,32,24,8,40,40),
 mk('Glass Harbour','Oblique Strategy','9A','#C46F1E',125,'5:51',0,152,16,48,32,8,48,32),
 mk('Night Ferry','Aurelia Vance','9A','#C46F1E',126,'6:20',16,160,40,48,24,8,40,40),
 mk('Paper Satellites','Faultline Radio','10A','#B9B91C',126,'5:36',16,144,32,40,24,8,40,32)];
const SIGNAL=mk('Signal Lost','Kessa','3B','#3F8FE0',136,'5:28',0,152,16,56,8,8,64,32);
const BAR=60/124*4;
const hash=n=>{const s=Math.sin(n*127.1+11.7)*43758.5453;return s-Math.floor(s)};
const clamp=(v,a,b)=>v<a?a:v>b?b:v, ease=x=>{x=clamp(x,0,1);return 1-Math.pow(1-x,3)};
function amps(kind,bar,f){
  const beat=f*4,p=beat%1,bi=Math.floor(beat),half=(beat*2)%1;let l=0,m=0,h=0;
  if(kind==='DROP'){l=p<.42?Math.pow(1-p/.42,.8):p>.5&&p<.9?.7+.1*hash(bar%4*7+bi):.2;m=p<.4?.55*(1-p):p>.5&&p<.75?.62:.3;h=.16+(p>.48&&p<.6?.34:0)+(p<.08?.3:0)}
  else if(kind==='BREAK'){m=.62+.12*Math.sin((bar+f)*1.57)+(bi%2?.05:-.04);l=.34;h=.17+.05*Math.sin((bar%4+f)*1.57)}
  else if(kind==='BUILD'){const r=(bar%8+f)/8;m=.4+.38*r*(half<.6?1:.7);l=.36*(p<.4?1:.6);h=.14+.26*r}
  else {l=p<.34?.82*Math.pow(1-p/.34,.8):.1;m=p>.5&&p<.7?.4:.2;h=.1+(p>.48&&p<.58?.24:0)}
  return [l,m,h];
}
function column(g,x,mid,l,m,hi){const r=(a,col)=>{const q=clamp(a,0,1)*mid*.95;g.fillStyle=col;g.fillRect(x,mid-q,1,q*2)};r(l,C.low);if(m>l)r(m,C.mid);r(Math.min(l,m),C.lowmid);r(hi,C.high)}
const tiles={};
function tile(kind,bar,ppb,h,dpr){
  const v=kind==='BUILD'?bar%8:bar%4,k=[kind,v,ppb.toFixed(2),h.toFixed(1),dpr].join();if(tiles[k])return tiles[k];
  const w=Math.max(1,Math.round(ppb*dpr)),H=Math.round(h*dpr),c=document.createElement('canvas');c.width=w;c.height=H;const g=c.getContext('2d');
  for(let x=0;x<w;x++){const [l,m,hi]=amps(kind,v,(x+.5)/w);column(g,x,H/2,l*(.84+.3*hash(x*1.7+v*91)),m*(.86+.26*hash(x*3.1+v*17)),hi*(.8+.5*hash(x*2.3+v)))}
  return tiles[k]=c;
}
// a whole song, drawn small: one even band per section, as the set list draws it
const wholes=new Map();
function whole(tr,w,h,dpr){
  const W=Math.max(1,Math.round(w*dpr)),H=Math.max(2,Math.round(h*dpr)),k=tr.title+W+'x'+H;if(wholes.has(k))return wholes.get(k);if(wholes.size>160)wholes.clear();
  const c=document.createElement('canvas');c.width=W;c.height=H;const g=c.getContext('2d');
  const E={INTRO:[.42,.24,.17],DROP:[.92,.42,.32],BREAK:[.24,.52,.1],BUILD:[.46,.3,.22],OUTRO:[.44,.24,.17]};
  for(let x=0;x<W;x++){const s=secAt(tr,(x+.5)/W*tr.bars),e=E[s.n],j=.84+.22*hash(x*1.3+tr.bpm);column(g,x,H/2,e[0]*j,e[1]*(.85+.25*hash(x*2.9)),e[2]*(.8+.4*hash(x*4.7)))}
  wholes.set(k,c);return c;
}
function secAt(tr,bar){for(const s of tr.secs)if(bar>=s.b&&bar<s.b+s.l)return s;return null}
function wave(g,tr,x0,y,w,h,ppb,dpr){
  const a=Math.max(Math.floor(-x0/ppb),0),b=Math.min(Math.ceil((w-x0)/ppb),tr.bars);
  for(let i=a;i<b;i++)g.drawImage(tile(secAt(tr,i).n,i,ppb,h,dpr),x0+i*ppb,y,ppb+.4,h);
}
const font=(g,s,w=600,f='"IBM Plex Sans",sans-serif')=>g.font=w+' '+s+'px '+f;
const text=(g,t,x,y,s,w,col,al='left')=>{font(g,s,w);g.fillStyle=col;g.textAlign=al;g.textBaseline='middle';g.fillText(t,x,y)};
const keyChip=(g,tr,x,y,w,h,s)=>{g.fillStyle=tr.keyc;g.beginPath();g.roundRect(x,y,w,h,3);g.fill();text(g,tr.key,x+w/2,y+h/2+.5,s,700,'#fff','center')};
function skew(g,x,y,w,h,fill,stroke){g.beginPath();g.moveTo(x+4,y);g.lineTo(x+w+4,y);g.lineTo(x+w,y+h);g.lineTo(x,y+h);g.closePath();if(fill){g.fillStyle=fill;g.fill()}if(stroke){g.strokeStyle=stroke;g.lineWidth=1.5;g.stroke()}}
function chips(g,x,y,s=1){const w=26*s,h=12*s;[['VOX','#34F06F'],['INST','#FF4E5E'],['DRMS','#3D8BFF']].forEach(([t,c],i)=>{const X=x+i*(w+5*s);skew(g,X,y,w,h,c);text(g,t,X+w/2+2,y+h/2+.5,8.5*s,700,'#000','center')})}
function disc(g,x,y,r,bpm,frac,sec){
  g.fillStyle=C.bg;g.beginPath();g.arc(x,y,r,0,7);g.fill();
  g.lineWidth=Math.max(2,r*.06);g.strokeStyle='#23123A';g.beginPath();g.arc(x,y,r,0,7);g.stroke();
  g.strokeStyle='#7BE35A';g.beginPath();g.arc(x,y,r,-Math.PI/2,-Math.PI/2+Math.PI*2*(1-frac));g.stroke();
  g.lineWidth=1;g.strokeStyle='#2C1546';for(const k of [.84,.72]){g.beginPath();g.arc(x,y,r*k,0,7);g.stroke()}
  const gr=g.createLinearGradient(0,y-r*.55,0,y+r*.55);gr.addColorStop(0,'#4A4550');gr.addColorStop(.4,'#07020A');gr.addColorStop(.62,'#07020A');gr.addColorStop(1,'#7A1F6A');g.fillStyle=gr;g.beginPath();g.arc(x,y,r*.55,0,7);g.fill();
  const a=sec*3.49-2.2;g.strokeStyle='#FFA8D6';g.lineWidth=2;g.beginPath();g.moveTo(x+Math.cos(a)*r*.62,y+Math.sin(a)*r*.62);g.lineTo(x+Math.cos(a)*r*.84,y+Math.sin(a)*r*.84);g.stroke();
  g.fillStyle='#07020A';g.fillRect(x-r*.5,y-r*.18,r,r*.36);text(g,bpm.toFixed(1),x,y+1,r*.36,700,'#fff','center');
}
const windowBox=(g,x,y,w,h)=>{g.fillStyle='rgba(255,61,159,.36)';g.fillRect(x,y,w,h);g.strokeStyle=C.join;g.lineWidth=1.75;g.strokeRect(x+.9,y+.9,w-1.8,h-1.8)};
function mini(g,d,y,w,h,dpr,win){
  const tr=d.track;g.fillStyle='#07020A';g.fillRect(0,y,w,h);if(!tr)return;
  const ppb=w/tr.bars,top=y+15;
  tr.secs.forEach(s=>{const x=s.b*ppb;g.fillStyle=KIND[s.n];g.fillRect(x+.5,y+12,s.l*ppb-1,3);if(s.l*ppb>46)text(g,s.n+' '+s.l,x+3,y+6,9,500,C.bright)});
  g.drawImage(whole(tr,w,h-15,dpr),0,top,w,h-15);
  const px=clamp(d.pos,0,tr.bars)*ppb;g.fillStyle='rgba(7,2,10,.62)';g.fillRect(0,top,px,h-15);
  if(win!=null)windowBox(g,win*ppb,y+1,16*ppb,h-2);
  g.fillStyle=C.play;g.fillRect(px-1,y+4,2,h-4);
}
// one deck's scrolling waveform. o: ppb, ph (playhead x), line (bar), on (0..1), col, info
function deckMain(g,d,y,w,h,dpr,o){
  g.save();g.beginPath();g.rect(0,y,w,h);g.clip();g.fillStyle=C.wave;g.fillRect(0,y,w,h);
  const tr=d.track,ph=o.ph??w/2,ppb=o.ppb,col=o.col||C.join;
  if(tr){const x0=ph-d.pos*ppb,lx=x0+(o.line??0)*ppb;
    wave(g,tr,x0,y+7,w,h-9,ppb,dpr);
    for(let i=Math.max(0,Math.floor(-x0/ppb));i<=Math.min(tr.bars,(w-x0)/ppb);i++){const x=x0+i*ppb,s=secAt(tr,i);if(s){g.fillStyle=KIND[s.n];g.fillRect(x,y,ppb+.5,5)}
      g.fillStyle=i%4?'rgba(255,255,255,.5)':'rgba(255,255,255,.9)';g.fillRect(x-.75,y,1.5,h);g.fillStyle='rgba(255,255,255,.6)';for(let b=1;b<4;b++)g.fillRect(x+b*ppb/4,y,1,5)}
    if(o.line!=null&&o.on>0){g.globalAlpha=.24*o.on;g.fillStyle=col;g.fillRect(Math.max(lx,0),y,w,h);g.globalAlpha=o.on;g.fillRect(lx-1.5,y,3,h);g.globalAlpha=1}
  }
  if(o.info!==false&&tr){
    const gr=g.createLinearGradient(0,0,ph,0);gr.addColorStop(0,C.bg);gr.addColorStop(.42,'rgba(11,4,18,.86)');gr.addColorStop(1,'rgba(11,4,18,0)');g.fillStyle=gr;g.fillRect(0,y,ph,h);
    const small=w<480,r=Math.min(h*.34,small?28:44),cx=r+(small?14:20),cy=y+h*.42;
    disc(g,cx,cy,r,d.bpm||tr.bpm,clamp(d.pos/tr.bars,0,1),d.pos*BAR);const s=small?.7:.86;chips(g,cx-44*s-2,Math.min(cy+r+5,y+h-12*s-3),s);
    const tx=cx+r+(small?12:18),f=small?12.5:16;g.shadowColor='#000';g.shadowBlur=6;text(g,tr.title,tx,cy-f*.75,f,700,C.bright);if(!small)text(g,tr.artist,tx,cy+f*.4,f*.78,500,C.muted);g.shadowBlur=0;keyChip(g,tr,tx,cy+f*(small?.15:1.05),f*1.75,f*1.05,f*.7);
  }
  g.fillStyle=C.play;g.fillRect(ph-1.5,y,3,h);g.restore();
}
// blend = crossing bands, cut = split blocks, both from the set list
function joinIcon(g,x,y,r,style,fill){
  g.fillStyle=fill?C.join:'#16082A';g.strokeStyle=C.join;g.lineWidth=Math.max(1.5,r*.16);g.beginPath();g.arc(x,y,r,0,7);g.fill();g.stroke();const c=fill?'#16082A':C.join,q=r*.5;
  if(style==='cut'){g.fillStyle=c;g.fillRect(x-q,y-q*.75,q*.62,q*1.5);g.fillRect(x+q*.38,y-q*.75,q*.62,q*1.5);g.fillRect(x-.6,y-q,1.2,q*2)}
  else{g.strokeStyle=c;g.lineWidth=Math.max(1.6,r*.2);const v=q*.72;g.beginPath();g.moveTo(x-q,y-v);g.bezierCurveTo(x-q*.2,y-v*.5,x+q*.2,y+v*.5,x+q,y+v);g.moveTo(x-q,y+v);g.bezierCurveTo(x-q*.2,y+v*.5,x+q*.2,y-v*.5,x+q,y-v);g.stroke()}
}
const clock=(g,x,y,r,c)=>{g.strokeStyle=c;g.lineWidth=1.6;g.beginPath();g.arc(x,y,r,0,7);g.moveTo(x,y-r*.6);g.lineTo(x,y);g.lineTo(x+r*.5,y);g.stroke()};
function countChip(g,x,cy,n,col){g.fillStyle='#07020A';g.strokeStyle=col;g.lineWidth=1.75;g.beginPath();g.roundRect(x,cy-10,58,20,6);g.fill();g.stroke();clock(g,x+15,cy,5.5,col);text(g,n,x+37,cy+1,14,700,'#fff','center')}
// two decks. s: d1,d2 (track,pos), line,line2 (bars), on
function decks(g,y,w,h,dpr,s){
  const m=w<480?28:32,st=24,mh=(h-m*2-st)/2,ppb=w<480?72:112,ph=w/2;
  mini(g,s.d1,y,w,m,dpr,s.line);deckMain(g,s.d1,y+m,w,mh,dpr,{ppb,line:s.line,on:1});
  const cy=y+m+mh+st/2,L=w<480?40:78;g.fillStyle=C.bg;g.fillRect(0,cy-st/2,w,st);g.fillStyle=C.border;g.fillRect(ph-L,cy-1.5,L*2,3);g.fillStyle=C.ok;g.beginPath();g.arc(ph,cy,4.5,0,7);g.fill();
  if(s.count)countChip(g,w-68,cy,s.count,C.join);
  mini(g,s.d2,y+m+mh+st,w,m,dpr,s.line2);deckMain(g,s.d2,y+m*2+mh+st,w,mh,dpr,{ppb,line:s.line2,on:1});
}
// the set list screen. s: songs, row(i) 0..1, join(i) 0..1, style(i), flash(i), play:{i,pos,count}
function setList(g,x,y,w,head,rh,dpr,s){
  const small=w<560,n=s.songs.length;g.fillStyle='#150827';g.fillRect(x,y,w,head+rh*n);
  text(g,s.name||'Harbour Friday',x+16,y+head/2+1,small?14:16,700,s.named===false?C.muted:C.bright);
  const pill=(px,t,c,ic)=>{font(g,12.5,700);const pw=g.measureText(t).width+36;g.fillStyle='#07020A';g.strokeStyle=C.border;g.lineWidth=1;g.beginPath();g.roundRect(px,y+head/2-11,pw,22,11);g.fill();g.stroke();ic(px+13,y+head/2);text(g,t,px+25,y+head/2+1,12.5,700,C.bright);return px+pw+7};
  const got=s.songs.filter((_,i)=>s.row(i)>.5).length,gj=s.songs.slice(1).filter((_,i)=>s.join(i)>.5).length;
  let px=x+(small?122:150);px=pill(px,String(got),0,(a,b)=>{g.fillStyle='#FFA8D6';g.beginPath();g.arc(a-1,b+3,2.6,0,7);g.fill();g.fillRect(a+.6,b-5,1.4,8)});pill(px,gj+'/4',0,(a,b)=>{g.strokeStyle=C.join;g.lineWidth=1.5;g.beginPath();g.roundRect(a-6,b-2.5,6.5,5,2.5);g.stroke();g.beginPath();g.roundRect(a-.5,b-2.5,6.5,5,2.5);g.stroke()});
  const on=!!s.play;g.beginPath();g.roundRect(x+w-(small?50:64),y+head/2-12,small?38:50,24,5);g.fillStyle=on?C.join:'transparent';g.strokeStyle=C.join;g.lineWidth=1.5;g.fill();g.stroke();g.fillStyle=on?'#150827':C.join;const bx=x+w-(small?31:39),by=y+head/2;if(on)g.fillRect(bx-5,by-5,10,10);else{g.beginPath();g.moveTo(bx-4,by-6);g.lineTo(bx+6,by);g.lineTo(bx-4,by+6);g.fill()}
  const K=clamp(rh/44,.8,1.25),rail=x+(small?34:50),kx=x+(small?54:84),tx=small?kx+36:kx+(w>640?112:98),wx=x+(small?w*.6:w*.5),we=x+w-(small?12:54),ww=we-wx;
  s.songs.forEach((tr,i)=>{const a=ease(s.row(i)),ry=y+head+rh*i,cy=ry+rh/2,done=on&&i<s.play.i,cur=on&&i===s.play.i;
    if(i%2===0){g.fillStyle='rgba(7,2,10,.3)';g.fillRect(x,ry,w,rh)}if(cur){g.fillStyle='rgba(255,61,159,.24)';g.fillRect(x,ry,w,rh);g.fillStyle=C.join;g.fillRect(x,ry,4,rh)}
    g.fillStyle='rgba(64,30,90,.55)';g.fillRect(x,ry,w,1);
    text(g,i+1,x+(small?11:22),cy,12*Math.min(K,1.1),700,cur?C.bright:C.muted,'center');
    if(a<=0)return;g.save();g.globalAlpha=a*(done?.42:1);const o=(1-a)*24;
    keyChip(g,tr,kx+o,cy-9,30,18,11);if(!small)text(g,tr.bpm.toFixed(1),kx+42+o,cy+.5,14,700,C.join);
    const long=!small&&w>640,two=!long&&rh>40||long&&rh>52;text(g,tr.title,tx+o,cy-(two?8:0),small?13:14.5,700,C.bright);if(two)text(g,tr.artist,tx+o,cy+10,small?11:12,500,C.muted);
    if(!small)text(g,tr.time,x+w-14,cy+.5,12,500,C.muted,'right');
    const wh=Math.min(rh-8,56),wy=cy-wh/2,b=ww/tr.bars,cw=ww*a;g.beginPath();g.rect(wx,wy,cw,wh);g.clip();
    tr.secs.forEach(q=>{g.fillStyle=KIND[q.n];g.fillRect(wx+q.b*b+.5,wy,q.l*b-1,3)});g.drawImage(whole(tr,ww,Math.round((wh-4)/8)*8,dpr),wx,wy+4,ww,wh-4);
    const ji=i>0?ease(s.join(i-1)):0,jo=i<n-1?ease(s.join(i)):0,sh='rgba(16,7,30,.68)',pk='rgba(255,61,159,.42)',lenO=i<n-1&&s.style(i)==='cut'?8:16,lenI=i>0&&s.style(i-1)==='cut'?8:16;
    if(ji>0){g.globalAlpha*=ji;g.fillStyle=sh;g.fillRect(wx,wy,tr.in*b,wh);g.fillStyle=pk;g.fillRect(wx+tr.in*b,wy,lenI*b,wh);g.fillStyle=C.join;g.fillRect(wx+tr.in*b,wy,2,wh);g.globalAlpha=a*(done?.42:1)}
    if(jo>0){g.globalAlpha*=jo;g.fillStyle=sh;g.fillRect(wx+(tr.out+lenO)*b,wy,ww,wh);g.fillStyle=pk;g.fillRect(wx+tr.out*b,wy,lenO*b,wh);g.fillStyle=C.join;g.fillRect(wx+(tr.out+lenO)*b-2,wy,2,wh);g.globalAlpha=a*(done?.42:1)}
    if(cur){g.fillStyle='rgba(16,7,30,.55)';g.fillRect(wx,wy,s.play.pos*b,wh);g.fillStyle=C.play;g.fillRect(wx+s.play.pos*b-1,wy,2.5,wh)}
    g.restore()});
  for(let i=0;i<n-1;i++){const a=ease(s.join(i));if(a<=0)continue;const jy=y+head+rh*(i+1),r=clamp(rh*.26,8,12);
    g.globalAlpha=a;g.fillStyle=C.border;g.fillRect(rail-1,jy-rh+(i?r:rh*.5),2,rh-(i?r*2:rh*.5+r));
    if(on&&s.play.i===i&&s.play.count){g.fillStyle='#150827';g.strokeStyle=C.join;g.lineWidth=2;g.beginPath();const cw=small?34:48;g.roundRect(rail-cw/2,jy-(small?9:11),cw,small?18:22,11);g.fill();g.stroke();clock(g,rail-cw*.22,jy,small?4.5:5.5,C.join);text(g,s.play.count,rail+cw*.2,jy+1,small?12:13,700,'#fff','center')}
    else if(on&&i<s.play.i){g.fillStyle='#150827';g.strokeStyle=C.ok;g.lineWidth=1.8;g.beginPath();g.arc(rail,jy,r,0,7);g.fill();g.stroke();g.beginPath();g.moveTo(rail-r*.4,jy);g.lineTo(rail-r*.1,jy+r*.32);g.lineTo(rail+r*.45,jy-r*.32);g.stroke()}
    else{const f=s.flash?s.flash(i):0;if(f>0){g.globalAlpha=a*f*.5;g.fillStyle=C.join;g.beginPath();g.arc(rail,jy,r*(1.2+1.4*(1-f)),0,7);g.fill();g.globalAlpha=a}joinIcon(g,rail,jy,r*(.6+.4*a),s.style(i),f>.3)}
    g.globalAlpha=1}
}
// draws while on screen; ?t=12 freezes; reduced motion shows the still moment
function stage(canvas,{len,still,draw,tick}){
  const q=new URLSearchParams(location.search).get('t'),fixed=q!=null?+q:matchMedia('(prefers-reduced-motion:reduce)').matches?still:null;
  const g=canvas.getContext('2d');let w,h,dpr,vis=false,t0=null,last=0;
  const size=()=>{const b=canvas.getBoundingClientRect();dpr=Math.min(2,devicePixelRatio||1);w=b.width;h=b.height;canvas.width=w*dpr;canvas.height=h*dpr};
  const paint=t=>{g.setTransform(dpr,0,0,dpr,0,0);g.globalAlpha=1;g.clearRect(0,0,w,h);draw(g,w,h,dpr,t);tick&&tick(t)};
  const loop=now=>{if(!vis)return;requestAnimationFrame(loop);if(now-last<24)return;last=now;t0??=now;paint(((now-t0)/1000)%len)};
  new ResizeObserver(()=>{size();paint(fixed??(t0==null?0:((last-t0)/1000)%len))}).observe(canvas);
  document.fonts.ready.then(()=>{size();paint(fixed??0)});
  if(fixed==null)new IntersectionObserver(e=>{const v=e[0].isIntersecting;if(v&&!vis){vis=true;requestAnimationFrame(loop)}else vis=v},{threshold:.15}).observe(canvas);
}

// round 2: the set list with songs that move. s.rows: [{tr,slot,a,lift,inA,outA}], s.joins: [{slot,plan(0..1),a,flash}], s.n rows, s.play
const COPPER=mk('Copper Wire','Iris Kade','10A','#B9B91C',127,'6:11',16,152,32,48,24,8,40,32);
const arrow=(g,x,y,s=1)=>{g.save();g.translate(x,y);g.scale(s,s);g.beginPath();g.moveTo(0,0);g.lineTo(0,19);g.lineTo(4.6,14.8);g.lineTo(7.8,21.6);g.lineTo(10.8,20.2);g.lineTo(7.7,13.6);g.lineTo(13.6,13.2);g.closePath();g.fillStyle='#fff';g.strokeStyle='#07020A';g.lineWidth=1.6;g.shadowColor='#000';g.shadowBlur=6;g.fill();g.shadowBlur=0;g.stroke();g.restore()};
function setBoard(g,w,head,rh,dpr,s){
  const small=w<560,rows=s.rows,H=head+rh*s.n;g.fillStyle='#150827';g.fillRect(0,0,w,H);
  text(g,'Harbour Friday',16,head/2+1,small?14:16,700,C.bright);
  const pill=(px,t,ic)=>{font(g,12.5,700);const pw=g.measureText(t).width+36;g.fillStyle='#07020A';g.strokeStyle=C.border;g.lineWidth=1;g.beginPath();g.roundRect(px,head/2-11,pw,22,11);g.fill();g.stroke();ic(px+13,head/2);text(g,t,px+25,head/2+1,12.5,700,C.bright);return px+pw+7};
  let px=pill(small?122:150,String(s.count),(a,b)=>{g.fillStyle='#FFA8D6';g.beginPath();g.arc(a-1,b+3,2.6,0,7);g.fill();g.fillRect(a+.6,b-5,1.4,8)});
  pill(px,s.joins.filter(j=>j.plan>.5).length+'/'+(s.count-1),(a,b)=>{g.strokeStyle=C.join;g.lineWidth=1.5;for(const d of [-6,-.5]){g.beginPath();g.roundRect(a+d,b-2.5,6.5,5,2.5);g.stroke()}});
  const on=!!s.play,bw=small?38:50,bx=w-14-bw,by=head/2;g.beginPath();g.roundRect(bx,by-12,bw,24,5);g.fillStyle=on?C.join:'#150827';g.strokeStyle=C.join;g.lineWidth=1.5;g.fill();g.stroke();g.fillStyle=on?'#150827':C.join;const cx=bx+bw/2;if(on)g.fillRect(cx-5,by-5,10,10);else{g.beginPath();g.moveTo(cx-4,by-6);g.lineTo(cx+6,by);g.lineTo(cx-4,by+6);g.fill()}
  const K=clamp(rh/44,.8,1.1),rail=small?34:50,kx=small?54:84,tx=small?kx+36:kx+(w>640?112:98),wx=small?w*.6:w*.5,ww=w-(small?12:54)-wx;
  for(let i=0;i<Math.round(s.n);i++){const ry=head+rh*i;if(i%2===0){g.fillStyle='rgba(7,2,10,.3)';g.fillRect(0,ry,w,rh)}g.fillStyle='rgba(64,30,90,.55)';g.fillRect(0,ry,w,1)}
  g.save();g.beginPath();g.rect(0,head,w,H-head);g.clip();
  const one=r=>{const tr=r.tr,ry=head+rh*r.slot,cy=ry+rh/2,i=Math.round(r.slot),cur=on&&i===s.play.i,done=on&&i<s.play.i,al=r.a*(done?.42:1);
    if(cur){g.fillStyle='rgba(255,61,159,.24)';g.fillRect(0,ry,w,rh);g.fillStyle=C.join;g.fillRect(0,ry,4,rh)}
    if(r.lift>0){g.globalAlpha=r.lift;g.shadowColor='#000';g.shadowBlur=18;g.fillStyle='#3A1450';g.fillRect(0,ry,w,rh);g.shadowBlur=0;g.strokeStyle=C.join;g.lineWidth=1.5;g.strokeRect(.75,ry+.75,w-1.5,rh-1.5);g.globalAlpha=1}
    text(g,i+1,small?11:22,cy,12*K,700,cur||r.lift>.5?C.bright:C.muted,'center');
    g.save();g.globalAlpha=al;keyChip(g,tr,kx,cy-9,30,18,11);if(!small)text(g,tr.bpm.toFixed(1),kx+42,cy+.5,14,700,C.join);
    const two=rh>50;text(g,tr.title,tx,cy-(two?8:0),small?13:14.5,700,C.bright);if(two)text(g,tr.artist,tx,cy+10,small?11:12,500,C.muted);if(!small)text(g,tr.time,w-14,cy+.5,12,500,C.muted,'right');
    const wh=Math.min(rh-8,56),wy=cy-wh/2,b=ww/tr.bars;g.beginPath();g.rect(wx,wy,ww,wh);g.clip();
    tr.secs.forEach(q=>{g.fillStyle=KIND[q.n];g.fillRect(wx+q.b*b+.5,wy,q.l*b-1,3)});g.drawImage(whole(tr,ww,Math.round((wh-4)/8)*8,dpr),wx,wy+4,ww,wh-4);
    const win=(k,dx,dl,at,edge)=>{if(k<=0)return;g.globalAlpha=al*k;g.fillStyle='rgba(16,7,30,.68)';g.fillRect(dx,wy,dl,wh);g.fillStyle='rgba(255,61,159,.42)';g.fillRect(wx+at*b,wy,16*b,wh);g.fillStyle=C.join;g.fillRect(edge,wy,2,wh)};
    win(r.inA,wx,tr.in*b,tr.in,wx+tr.in*b);win(r.outA,wx+(tr.out+16)*b,ww,tr.out,wx+(tr.out+16)*b-2);g.globalAlpha=al;
    if(cur){g.fillStyle='rgba(16,7,30,.55)';g.fillRect(wx,wy,s.play.pos*b,wh);g.fillStyle=C.play;g.fillRect(wx+s.play.pos*b-1,wy,2.5,wh)}g.restore()};
  rows.filter(r=>!(r.lift>0)).forEach(one);
  const r=clamp(rh*.26,8,12);
  s.joins.forEach(j=>{if(j.a<=0)return;const jy=head+rh*(j.slot+1);g.globalAlpha=j.a;
    if(on&&s.play.i===j.slot&&s.play.count){const cw=small?34:48;g.fillStyle='#150827';g.strokeStyle=C.join;g.lineWidth=2;g.beginPath();g.roundRect(rail-cw/2,jy-(small?9:11),cw,small?18:22,11);g.fill();g.stroke();clock(g,rail-cw*.22,jy,small?4.5:5.5,C.join);text(g,s.play.count,rail+cw*.2,jy+1,small?12:13,700,'#fff','center')}
    else if(on&&j.slot<s.play.i){g.fillStyle='#150827';g.strokeStyle=C.ok;g.lineWidth=1.8;g.beginPath();g.arc(rail,jy,r,0,7);g.fill();g.stroke();g.beginPath();g.moveTo(rail-r*.4,jy);g.lineTo(rail-r*.1,jy+r*.32);g.lineTo(rail+r*.45,jy-r*.32);g.stroke()}
    else{if(j.plan<1){g.fillStyle='#150827';g.strokeStyle='#8A6FA8';g.lineWidth=1.6;g.setLineDash([3.4,3]);g.beginPath();g.arc(rail,jy,r*.86,0,7);g.fill();g.stroke();g.setLineDash([])}
      if(j.plan>0){const f=clamp(1-j.age/1.2,0,1);if(f>0){g.globalAlpha=j.a*f*.45;g.fillStyle=C.join;g.beginPath();g.arc(rail,jy,r*(1.1+1.2*(1-f)),0,7);g.fill()}g.globalAlpha=j.a*j.plan;joinIcon(g,rail,jy,r*(.6+.4*j.plan),'blend',on&&s.play.i===j.slot&&s.play.mix)}}
    g.globalAlpha=1});
  rows.filter(r=>r.lift>0).forEach(one);g.restore();
  return {start:[cx,by],grip:q=>[small?20:34,head+rh*(q+.5)]};
}
