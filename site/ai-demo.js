/* The "Bring your own AI" demo (index.html, section #ai): a chat beside a clip of the real app. The clip is the clock: every
   chat message is timed to it (SiteCaptures/scenarios.py, "assistant", 20 s). All songs and artists are made up. It plays only
   while on screen; reduced motion shows one still, with all three requests answered. */
(function(){
  var root = document.querySelector('#ai .duo.live');
  if (!root) return;
  const LEN = 20, PLAY = 15;
  // When each message shows; the DJ's own lines are typed first, from..to. The clip loads deck 2 at 4.4, syncs it at 5.4, sets the cue at 11.2.
  const SHOWN = [-1,-1,3.2,6,10,11.8], TYPED = {2:[1.2,3], 4:[7.8,9.8]};
  // Pulses along the wire: [when, 1 = to Sholto, -1 = back].
  const PULSES = [[3.9,1],[5.5,-1],[10.7,1],[11.3,-1]];

  const one = q => root.querySelector(q);
  const video = one('video'), typing = one('.typing'), dots = one('.dots'), pick = one('.pick'), pulse = one('.wire i'), caption = one('.say');
  const messages = Array.from(root.querySelectorAll('.msg')), lines = messages.map(m => m.textContent.trim());
  const asks = Object.keys(TYPED).map(Number), captions = [caption.textContent, 'You press PLAY. The mix is yours.'];
  const setText = (e,t) => { if (e.textContent!==t) e.textContent = t; };

  function chat(t){
    const ending = t>LEN-.5;                                  // the first request is typed again as the clip starts over
    messages.forEach((m,i) => m.classList.toggle('on', i<2 || (t>=SHOWN[i] && !ending)));
    const now = ending ? 0 : asks.find(i => t>=TYPED[i][0] && t<SHOWN[i]);
    if (now==null) setText(typing,'');
    else {
      const part = ending ? 1 : Math.min(1,(t-TYPED[now][0])/(TYPED[now][1]-TYPED[now][0]));
      setText(typing,lines[now].slice(0,Math.ceil(lines[now].length*part)));
    }
    dots.classList.toggle('on', asks.some(i => t>=SHOWN[i]+.2 && t<SHOWN[i+1]));
    pick.classList.toggle('got', t>=SHOWN[2] && !ending);
    const sent = PULSES.find(p => t>=p[0] && t<p[0]+.5);
    pulse.style.opacity = sent ? 1 : 0;
    if (sent){
      let p = (t-sent[0])/.5; if (sent[1]<0) p = 1-p;
      const stacked = innerWidth<=900;
      pulse.style.left = stacked ? '' : p*100+'%'; pulse.style.top = stacked ? p*100+'%' : '';
    }
    setText(caption, captions[t>=PLAY-.3 && !ending ? 1 : 0]);
  }

  if (matchMedia('(prefers-reduced-motion: reduce)').matches || !('IntersectionObserver' in window)){
    video.poster = video.dataset.still; chat(LEN-1); return;
  }
  let visible = false;
  function frame(){ if (!visible) return; chat(video.currentTime); requestAnimationFrame(frame); }
  chat(0);
  new IntersectionObserver(es => {
    const v = es[es.length-1].isIntersecting; if (v===visible) return;
    visible = v; root.classList.toggle('run',v);
    if (v){ const p = video.play(); if (p && p.catch) p.catch(() => {}); requestAnimationFrame(frame); } else video.pause();
  },{threshold:.15}).observe(root);
})();
