// Run after build.mjs. Open the generated file in an isolated browser profile.
// Synthetic devices only. Nothing in this harness ships in Little-Lights.html.
import {readFileSync,writeFileSync} from 'node:fs';
import assert from 'node:assert/strict';
const html=readFileSync(new URL('Little-Lights.html',import.meta.url),'utf8');
assert.match(html,/connect-src 'none'/);
assert.doesNotMatch(html,/MediaRecorder|AudioWorklet|WebSocket|sendBeacon|XMLHttpRequest|indexedDB|fetch\(|\.src\s*=|createScriptProcessor/);
assert.equal(html.match(/source\.connect\(analyser\)/g)?.length,1);
assert.equal(html.match(/localStorage\.setItem\(/g)?.length,1);
assert.match(html,/samples\.fill\(0\)/);
function setupDevices() {
  let clock=0, next;
  window.requestAnimationFrame=fn=>{ next=fn; };
  window.step=seconds=>{ for(let i=0;i<Math.round(seconds*10);i++) next(clock+=100); };
  window.pad={connected:true,index:0,mapping:'standard',axes:[0,0],buttons:Array.from({length:16},()=>({pressed:false}))};
  navigator.getGamepads=()=>[pad];
  window.opened=window.closedCount=window.testLevel=0;
  Object.defineProperty(navigator,'mediaDevices',{value:{async getUserMedia(opts) {
    if(window.denyMic) throw Error('denied');
    if(opts.video!==false) throw Error('video requested');
    opened++;
    const track={stop(){closedCount++;}};
    return {getTracks:()=>[track],getAudioTracks:()=>[track]};
  }}});
  const sink={getFloatTimeDomainData(buffer){buffer.fill(testLevel);}};
  AudioContext.prototype.createAnalyser=()=>sink;
  AudioContext.prototype.createMediaStreamSource=()=>({
    connect(node){ if(node!==sink) throw Error('mic leaked'); },disconnect(){}
  });
}
async function exercise() {
  function check(pass,meaning) { if(!pass) throw Error(meaning); }
  const out=document.createElement('pre'); document.body.prepend(out);
  out.style.cssText='white-space:pre-wrap;text-align:left';
  const log=s=>out.textContent+=s+'\n';
  const notesBefore=JSON.stringify(localStorage), tabBefore=JSON.stringify(sessionStorage);
  try {
    for(const mode of ['keyboard','pad','touch']) for(const v of ['A','B']) for(let i=0;i<3;i++) {
      choose(i,v);
      if(i===2 && v==='A') {
        check(!meter && opened===closedCount,'permission before adult');
        $('enable').click(); await Promise.resolve();
        check(meter && opened===closedCount+1,'mic activation');
      }
      step(.2);
      function send(pressed,key='act') {
        const code={act:'Space',left:'ArrowLeft',right:'ArrowRight'}[key];
        if(mode==='keyboard') window.dispatchEvent(new KeyboardEvent(pressed?'keydown':'keyup',{code}));
        if(mode==='pad') pad.buttons[{act:0,left:14,right:15}[key]].pressed=pressed;
        if(mode==='touch') $(key).dispatchEvent(new PointerEvent(pressed?'pointerdown':'pointerup',{pointerId:3,pointerType:'touch'}));
        step(.1);
      }
      const tap=key=>{ send(true,key); send(false,key); };
      const at=phase=>check(toy.phase===phase,[mode,v,i,phase,toy.phase].join(' '));
      if(i===0) {
        send(true); if(v==='B') send(false);
        step(6.1); at('gap');
        if(v==='B') send(true); send(false); at('dark');
        step(2.6); at('dark'); step(.5); at('light');
        step(3.1); at('wobble'); tap(); step(6); at('together');
        step(4.1); at('wobble'); step(6.1); at('beam');
        step(4.1); at('sail'); send(true); step(13.3); at('wave');
        check(toy.blink,'blink'); send(false);
      } else if(i===1) {
        tap(); tap(); at('offer'); tap('left'); tap(); tap(); tap(); at('song');
        check(toy.stalls[2]==='gold','missing hole');
        step(6); tap('left'); tap('left'); tap('left'); tap();
        check(toy.stalls.every(s=>s==='color'),'repair');
      } else {
        const loud=on=>{if(v==='A') testLevel=on?.05:0; else send(on);};
        tap(); loud(true); step(8.3); at('gold'); loud(false); step(4.5); at('gold');
        loud(true); step(.2); loud(false); step(4.6); at('gold'); step(.5); at('bloom');
        check(!meter && opened===closedCount,'live microphone');
      }
      log('PASS '+titles[i]+' '+v+' '+mode);
      $('again').click(); if($('consent').open) $('instead').click();
      step(.2); $('help').click(); step(.2); leave();
      check(!held.size && !meter,'stuck');
    }
    window.denyMic=true; start(2,'A'); await Promise.resolve();
    check(variant==='B','denied fallback');
    let seed=150;
    function rand(){seed=(Math.imul(seed,1664525)+1013904223)>>>0; return seed/4294967296;}
    for(let i=0;i<3;i++) {
      start(i,'B'); step(.1);
      for(let k=0;k<2000;k++) {
        const n=[0,14,15][Math.floor(rand()*(i===1?3:1))];
        if(rand()<.45) pad.buttons[n].pressed=!pad.buttons[n].pressed;
        if(rand()<.02) pad.connected=!pad.connected;
        if(rand()<.015) $('again').click();
        step(.1);
      }
      pad.connected=false; step(.2); check(!held.size,'disconnect');
      pad.buttons.forEach(x=>x.pressed=false); pad.connected=true; step(.1);
      $('again').click(); step(.1); pad.buttons[0].pressed=true; step(.2);
      check(i===0 ? toy.phase==='walk' : i===1 ? toy.stalls[0]==='color' : held.size>0,'restart');
      pad.buttons[0].pressed=false; step(.1); leave();
    }
    log('PASS 600 seconds seeded virtual-time input, disconnects, restart, denied mic');
    check(JSON.stringify(localStorage)===notesBefore && JSON.stringify(sessionStorage)===tabBefore,'storage changed');
    check(!performance.getEntriesByType('resource').length,'subrequest');
    log('PASS no resources or storage changes during play, mic opens/stops '+opened+'/'+closedCount);
    log('ALL PASS');
  } catch(e) {log('FAIL '+e.stack);}
}
const fixture=html.replace("'use strict';",()=>"'use strict';\n("+setupDevices+")();")
  .replaceAll("little-lights-notes-v1","little-lights-test-only")
  .replace('</script>',()=>'\n('+exercise+')();</script>');
writeFileSync(process.argv[2]??'toys/Checks.local.html',fixture);
