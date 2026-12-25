const $ = id => document.getElementById(id);
const stage = $('scene');
let ctx = stage.getContext('2d'), variant = 'A', toy, game = -1, audio = null;
const circle = (x,y,r,fill) => oval(x,y,r,r,fill);
function oval(x,y,rx,ry,fill) {
  ctx.beginPath(); ctx.ellipse(x,y,rx,ry,0,0,Math.PI*2); ctx.fillStyle=fill; ctx.fill();
}
function box(x,y,w,h,r,fill) {
  ctx.beginPath(); ctx.roundRect(x,y,w,h,r); ctx.fillStyle=fill; ctx.fill();
}
function line(x,y,u,v,w,color) {
  ctx.beginPath(); ctx.lineCap='round'; ctx.moveTo(x,y); ctx.lineTo(u,v);
  ctx.strokeStyle=color; ctx.lineWidth=w; ctx.stroke();
}
function glow(x,y,r,color) {
  const g=ctx.createRadialGradient(x,y,0,x,y,r);
  g.addColorStop(0,color); g.addColorStop(1,color+'00'); circle(x,y,r,g);
}
function unlock() {
  try {
    audio ??= new AudioContext();
    if(audio.state==='suspended') audio.resume().catch(()=>{});
  } catch { /* The pictures still work without audio. */ }
}
function tone(hz,seconds,volume=.07,delay=0,wave='sine') {
  if(!audio || audio.state!=='running') return;
  const t=audio.currentTime+delay, o=audio.createOscillator(), g=audio.createGain();
  o.type=wave; o.frequency.value=hz;
  g.gain.setValueAtTime(.0001,t); g.gain.exponentialRampToValueAtTime(volume,t+.012);
  g.gain.exponentialRampToValueAtTime(.0001,t+seconds);
  o.connect(g).connect(audio.destination); o.start(t); o.stop(t+seconds+.02);
}
const icons={
  left:'M39 24H9M23 10L9 24L23 38', right:'M9 24H39M25 10L39 24L25 38',
  star:'M24 4Q26 22 44 24Q26 26 24 44Q22 26 4 24Q22 22 24 4Z',
  hand:'M14 27V11a3 3 0 0 1 6 0v11V7a3 3 0 0 1 6 0v15V10a3 3 0 0 1 6 0v14V15a3 3 0 0 1 6 0v14C38 45 20 49 12 37L5 26Q5 19 11 24Z',
  mic:'M17 12a7 7 0 1 1 14 0v10a7 7 0 1 1-14 0ZM10 21a14 14 0 0 0 28 0M24 36v7m-7 0h14',
  sound:'M5 17H14L24 8V40L14 31H5ZM31 17Q38 24 31 31M37 10Q50 24 37 38'
};
function icon(id,name) {
  $(id).innerHTML='<svg viewBox="0 0 48 48" fill="none" stroke="currentColor" stroke-width="3.5" stroke-linejoin="round" stroke-linecap="round"><path d="'+icons[name]+'"/></svg>';
}
icon('left','left'); icon('right','right');
const games=[handToy,streetToy,quietToy];
const titles=['Hold My Hand','Let Me Do That For You','Loud, Then Quiet'];
const versions=[['Hold','Tap twice'],['Listen at the end','Watch the color'],['Microphone','Big button']];
let meter, stream, source, generation=0;
function stopMic() {
  generation++;
  stream?.getTracks().forEach(track=>track.stop());
  source?.disconnect();
  source=meter=stream=null; $('fallback').hidden=true;
}
async function microphone() {
  const token=++generation;
  try {
    if(!audio) throw Error();
    const input=await navigator.mediaDevices.getUserMedia({audio:{echoCancellation:true,autoGainControl:false},video:false});
    if(token!==generation) { input.getTracks().forEach(track=>track.stop()); return; }
    stream=input;
    stream.getAudioTracks()[0].onended=()=>{ if(token===generation) useButton(); };
    source=audio.createMediaStreamSource(stream);
    const analyser=audio.createAnalyser(); analyser.fftSize=1024;
    source.connect(analyser); // Deliberate dead end. Never connect to speakers.
    const samples=new Float32Array(analyser.fftSize);
    meter=()=>{
      analyser.getFloatTimeDomainData(samples);
      let energy=0;
      for(const n of samples) energy+=n*n;
      samples.fill(0);
      return Math.min(1,12*Math.sqrt(energy/samples.length));
    };
    $('which').textContent=titles[2]+' · A • Mic on';
  } catch { if(token===generation) useButton(); }
}
function useButton() {
  stopMic(); variant='B'; icon('act','sound'); $('which').textContent=titles[2]+' · B';
}
const held=new Map(), armed=new Map();
function down(id,key) {
  if(!toy || document.hidden || held.has(id) || (key!=='act' && game!==1)) return;
  const already=[...held.values()].includes(key);
  held.set(id,key); $(key).classList.add('down');
  if(!already) toy.press(key);
}
function up(id) {
  const key=held.get(id); if(!key) return;
  held.delete(id);
  if(![...held.values()].includes(key)) { $(key).classList.remove('down'); toy?.release(key); }
}
function releaseAll() { for(const id of held.keys()) up(id); armed.clear(); }
function leave() {
  releaseAll(); stopMic(); toy?.stop?.(); toy=null;
  $('play').hidden=true; $('shelf').hidden=false;
}
let startTime;
function start(i,v) {
  leave(); unlock(); game=i; variant=v; toy=games[i]();
  $('shelf').hidden=true; $('play').hidden=false; $('status').textContent='';
  $('which').textContent=titles[i]+' · '+v;
  $('left').hidden=$('right').hidden=i!==1;
  icon('act',i===0?'hand':i===1?'star':v==='A'?'mic':'sound');
  startTime=performance.now();
  if(i===2 && v==='A') { $('fallback').hidden=false; microphone(); }
  $('act').focus({preventScroll:true});
}
function choose(i,v) {
  if(i===2 && v==='A') { leave(); $('consent').showModal(); }
  else start(i,v);
}
$('enable').onclick=()=>{ $('consent').close(); start(2,'A'); };
$('instead').onclick=()=>{ $('consent').close(); start(2,'B'); };
$('fallback').onclick=useButton; $('home').onclick=leave;
$('again').onclick=()=>choose(game,variant);
$('help').onclick=()=>toy?.help();
games.forEach((factory,i)=>{
  const card=document.createElement('article'), preview=document.createElement('canvas');
  preview.width=960; preview.height=540;
  ctx=preview.getContext('2d'); factory().draw(); ctx=stage.getContext('2d');
  card.append(preview);
  const title=document.createElement('h2'); title.textContent=titles[i]; card.append(title);
  ['A','B'].forEach((v,j)=>{
    const b=document.createElement('button'); b.textContent=v+' · '+versions[i][j];
    b.onclick=()=>choose(i,v); card.append(b);
  });
  $('choices').append(card);
});
const keys={Space:'act',ArrowLeft:'left',ArrowRight:'right'};
addEventListener('keydown',e=>{
  if(e.code==='Escape' && toy) leave();
  if(!toy || !keys[e.code]) return;
  e.preventDefault();
  if(!e.repeat) { unlock(); down(e.code,keys[e.code]); }
});
addEventListener('keyup',e=>up(e.code));
for(const el of [stage,$('act'),$('left'),$('right')]) {
  el.onpointerdown=e=>{
    e.preventDefault(); unlock();
    if(el===stage && game===1) {
      const rc=el.getBoundingClientRect();
      toy.tap((e.clientX-rc.left)*960/rc.width,(e.clientY-rc.top)*540/rc.height);
    } else {
      if(e.isTrusted) el.setPointerCapture(e.pointerId);
      down(e.pointerId,el===stage?'act':el.id);
    }
  };
  el.onpointerup=el.onpointercancel=el.onlostpointercapture=e=>up(e.pointerId);
  el.oncontextmenu=e=>e.preventDefault();
}
function poll() {
  const active=new Set();
  let pads=[];
  try { pads=navigator.getGamepads?.() || []; } catch {}
  for(const p of pads) {
    if(!p?.connected || p.mapping!=='standard') continue;
    const values=[p.buttons[0]?.pressed,p.buttons[14]?.pressed || p.axes[0]<-.55,
      p.buttons[15]?.pressed || p.axes[0]>.55];
    active.add(p.index);
    if(!armed.has(p.index)) armed.set(p.index,false);
    if(!values.some(Boolean)) armed.set(p.index,true);
    if(!armed.get(p.index)) continue;
    ['act','left','right'].forEach((key,i)=>{
      const id='pad'+p.index+key;
      if(values[i]) down(id,key); else up(id);
    });
  }
  for(const index of armed.keys()) if(!active.has(index)) {
    for(const key of ['act','left','right']) up('pad'+index+key);
    armed.delete(index);
  }
}
addEventListener('blur',releaseAll);
document.addEventListener('visibilitychange',()=>{
  if(document.hidden) {
    releaseAll(); if(game===2 && variant==='A' && toy) useButton();
    audio?.suspend().catch(()=>{});
  } else audio?.resume().catch(()=>{});
});
addEventListener('pagehide',leave);
let last;
function frame(now) {
  const dt=Math.min(.1,Math.max(0,(now-(last??now))/1000)); last=now;
  if(toy && !document.hidden) {
    poll();
    const level=meter ? meter() : Number(variant==='B' && [...held.values()].includes('act'));
    toy.tick(dt,level);
    if(toy.phase==='bloom' && !$('fallback').hidden) {
      stopMic(); $('which').textContent=titles[2]+' · A • Mic off';
    }
    ctx.save(); toy.draw(); ctx.restore();
  }
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);

// Only an explicit adult note can write to browser storage.
const noteKey='little-lights-notes-v1', labels=['Laughed','Confused','Asked a question','Wanted help','Wandered off'];
let notes=[];
try {
  const old=JSON.parse(localStorage.getItem(noteKey));
  if(Array.isArray(old)) notes=old.filter(x=>typeof x==='string');
} catch {}
for(const label of labels) {
  const b=document.createElement('button'); b.dataset.note=label; b.textContent=label;
  $('events').append(b);
}
document.querySelectorAll('[data-note]').forEach(b=>b.onclick=()=>{
  const label=b.dataset.note;
  notes.push(titles[game]+' '+variant+' +'+Math.floor((performance.now()-startTime)/1000)+'s · '+
    (labels.includes(label)?label:'Again? '+label));
  try { localStorage.setItem(noteKey,JSON.stringify(notes)); $('status').textContent='Saved here · '+label; }
  catch { $('status').textContent='Session only · Copy before closing'; }
});
$('copy').onclick=async()=>{
  const text=notes.join('\n');
  if(!text) { $('status').textContent='No notes yet'; return; }
  try { await navigator.clipboard.writeText(text); }
  catch {
    const field=document.createElement('textarea'); document.body.append(field);
    field.value=text; field.select();
    if(!document.execCommand('copy')) { $('status').textContent='Select and copy the notes below'; return; }
    field.remove();
  }
  $('status').textContent='Copied · '+notes.length;
};
