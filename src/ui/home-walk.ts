import type { createFirstContact } from '../game/scene';
import { createDollhouse } from '../game/home/dollhouse';
import { goal, stairs, spawn, roomSpots, walkable, route, type Level, type Point } from '../game/home/blueprint';
import '../home-walk.css';

const dist=(a:Point,b:Point)=>Math.hypot(a[0]-b[0],a[1]-b[1]);
const keys=['w','a','s','d','arrowup','arrowdown','arrowleft','arrowright'];

export function createHomeWalk(view:ReturnType<typeof createFirstContact>|undefined,still:()=>boolean) {
  const panel=document.createElement('div');
  panel.id='home-walk';
  panel.tabIndex=-1;
  panel.hidden=true;
  panel.setAttribute('aria-label','Walk through the family home');
  panel.innerHTML=`
    <div class="house-intro"><small id="home-kicker">FAMILY HOME</small>
      <h2 id="home-place" aria-live="polite"></h2>
      <div class="level-picker"><button id="home-down">Ground</button><button id="home-up">Upstairs</button></div>
      <p id="home-area"></p><div id="home-spots"></div>
    </div>
    <div class="house-options"><button id="home-close">Back &nbsp; ×</button>
      <button id="home-zoom" aria-pressed="false">Follow</button></div>
    <div class="house-guide"><span id="home-move">Click a room to walk there</span>
      <span>WASD · Move &nbsp; / &nbsp; V · View</span></div>
    <div class="house-route"><small id="home-target"></small><button id="home-action"></button></div>
    <button id="home-goal" aria-label="Walk to the porch">◆</button>
    <button id="home-step" aria-label="Use the stairs">↗</button>`;
  const $=(id:string)=>panel.querySelector<HTMLElement>('#'+id)!;
  document.getElementById('play-area')!.appendChild(panel);
  let model:ReturnType<typeof createDollhouse>|undefined;
  let level:Level=0,point:Point=[...spawn],waypoints:Point[]=[],follow=false,carrying=false;
  let done:(()=>void)|undefined,room='',heading=0,stick:Point=[0,0],destination:'stairs'|'porch'|null=null;
  const held=new Set<string>();
  const active=()=>!panel.hidden;
  function release(){held.clear();stick=[0,0];}
  function focus(){panel.focus({preventScroll:true});}
  function refresh() {
    const place=roomSpots[level].reduce((a,b)=>dist(point,a.at)<dist(point,b.at)?a:b);
    if(room!==place.name) {
      room=place.name;
      $('home-place').textContent=room;
      panel.querySelectorAll('[data-room]').forEach(el=>el.setAttribute('aria-current',String(el.textContent===room)));
    }
    const close=dist(point,stairs[level])<2.25;
    const end=carrying&&!level&&dist(point,goal)<2;
    const text=end?'Meet the Core':destination==='porch'?'Go together':carrying&&!level?'Walk to porch':close?(level?'Go downstairs':'Go upstairs'):'Walk to stairs';
    if($('home-action').textContent!==text)$('home-action').textContent=text;
  }
  function choose(n:Level,start:Point=stairs[n]){
    level=n;point=[...start];waypoints=[];destination=null;room='';release();
    panel.dataset.level=String(n);
    $('home-down').setAttribute('aria-pressed',String(n===0));
    $('home-up').setAttribute('aria-pressed',String(n===1));
    $('home-area').textContent=n?'1,042 sq ft  ·  3 bedrooms':'844½ sq ft  ·  plus garage & porch';
    $('home-target').textContent=carrying?'ASSEMBLY MODULE  /  REAR PORCH':'EXPLORE BOTH FLOORS';
    $('home-step').textContent=n?'↙':'↗';
    $('home-spots').replaceChildren(...roomSpots[level].map(({name,at})=>{
      const b=document.createElement('button');b.textContent=name;b.dataset.room=name;
      b.onclick=()=>go(at,name==='Stairs'?'stairs':name==='Porch'&&carrying?'porch':null);
      return b;
    }));
    refresh();focus();
  }
  function close(){
    if(!active())return;
    release();waypoints=[];panel.hidden=true;document.body.classList.remove('in-house');
    document.querySelectorAll<HTMLElement>('[data-house-cover]').forEach(node=>{node.inert=false;delete node.dataset.houseCover;});
    view?.setRenderer(null);
    const callback=done;done=undefined;callback?.();
  }
  function arrive(){
    const intent=destination;destination=null;
    if(intent==='stairs'&&dist(point,stairs[level])<2.25)choose(level?0:1);
    if(carrying&&!level&&dist(point,goal)<2)close();
  }
  function go(at:Point,intent:typeof destination=null){
    release();focus();destination=intent;waypoints=route(level,point,at);
    if(!waypoints.length)arrive();
    refresh();
  }
  function act(){
    if(carrying&&!level){
      if(destination==='porch'||dist(point,goal)<2)close();
      else go(goal,'porch');
    }else if(dist(point,stairs[level])<2.25)choose(level?0:1);
    else go(stairs[level],'stairs');
  }
  function zoom(){
    follow=!follow;
    $('home-zoom').textContent=follow?'Overview':'Follow';
    $('home-zoom').setAttribute('aria-pressed',String(follow));
    panel.classList.toggle('following',follow);focus();
  }
  function render(dt:number){
    if(!model||!active())return;
    const dx=stick[0]+Number(held.has('d')||held.has('arrowright'))-Number(held.has('a')||held.has('arrowleft'));
    const dd=stick[1]+Number(held.has('s')||held.has('arrowdown'))-Number(held.has('w')||held.has('arrowup'));
    const mag=Math.hypot(dx,dd),manual=mag>.12;
    let remaining=dt*11;
    if(manual){
      waypoints=[];destination=null;
      heading=Math.atan2(dx,-dd);
      // Short substeps let the capsule slide beside counters even at low FPS.
      while(remaining>0){
        const step=Math.min(.18,remaining)/Math.max(1,mag);
        if(walkable(level,[point[0]+dx*step,point[1]]))point[0]+=dx*step;
        if(walkable(level,[point[0],point[1]+dd*step]))point[1]+=dd*step;
        remaining-=.18;
      }
    } else while(remaining>0&&waypoints.length) {
      const next=waypoints[0],len=dist(point,next);
      heading=Math.atan2(next[0]-point[0],point[1]-next[1]);
      if(len>remaining) {
        point=[point[0]+(next[0]-point[0])*remaining/len,point[1]+(next[1]-point[1])*remaining/len];
        remaining=0;
      } else {point=waypoints.shift()!;remaining-=len;}
    }
    if(!waypoints.length&&(destination||(carrying&&!level&&dist(point,goal)<1.5)))arrive();
    if(!active())return;
    refresh();
    model.frame(level,point,follow,!!waypoints.length||manual,still(),carrying,waypoints,dt,heading);
    const w=panel.clientWidth,h=panel.clientHeight;
    function pin(id:string,p:Point,visible:boolean) {
      const el=$(id),v=model!.project(p,w,h,1.45);
      el.hidden=!visible||v.x<18||v.x>w-18||v.y<18||v.y>h-18;
      if(!el.hidden)el.style.transform='translate(-50%,-50%) translate('+Math.round(v.x)+'px,'+Math.round(v.y)+'px)';
    }
    pin('home-goal',goal,carrying&&!level);pin('home-step',stairs[level],dist(point,stairs[level])>2.25);
  }
  function open(returning:boolean,onExit:()=>void){
    if(!view){onExit();return;}
    if(active())return;
    model??=createDollhouse(view.engine);
    done=onExit;carrying=returning;
    panel.hidden=false;document.body.classList.add('in-house');
    for(const el of document.querySelectorAll<HTMLElement>('.masthead,.below-scene,.play-area > :not(#home-walk)')){
      if(!el.inert){el.dataset.houseCover='';el.inert=true;}
    }
    $('home-kicker').textContent=returning?'RETURN HOME  /  01':'FAMILY HOME  /  01';
    $('home-close').textContent=returning?'Go together  →':'Back  ×';
    $('home-move').textContent=returning?'Bring the part to the gold signal':'Tap a room to walk there';
    if(follow)zoom();
    choose(0,spawn);view.setRenderer(render);
  }
  panel.addEventListener('click',e=>{
    if((e.target as Element).closest('button,.house-intro,.house-guide,.house-route')||!model)return;
    const r=panel.getBoundingClientRect();
    const p=model.unproject(e.clientX-r.left,e.clientY-r.top,r.width,r.height);
    if(dist(p,stairs[level])<1.95)go(stairs[level],'stairs');
    else if(carrying&&!level&&dist(p,goal)<2.6)go(goal,'porch');
    else if(p[0]>=0&&p[0]<=(level?28:38)&&p[1]>=0&&p[1]<=(level?51:60))go(p);
  });
  $('home-zoom').onclick=zoom;$('home-close').onclick=close;
  $('home-down').onclick=()=>level===0?focus():choose(0);
  $('home-up').onclick=()=>level===1?focus():choose(1);
  $('home-action').onclick=act;
  $('home-step').onclick=()=>go(stairs[level],'stairs');
  $('home-goal').onclick=()=>go(goal,'porch');
  function key(event:KeyboardEvent){
    const k=event.key.toLowerCase();
    if(k==='tab'||event.metaKey||event.ctrlKey||event.altKey)return;
    if((k===' '||k==='enter')&&(event.target as Element).closest('button'))return;
    event.preventDefault();
    if(event.repeat)return;
    if(k==='escape')close();
    else if(k==='v')zoom();
    else if(k===' '||k==='enter')act();
    else if(keys.includes(k))held.add(k);
  }
  return {active,open,act,release,key,stick:(x:number,d:number)=>{stick=[x,d];},
    up:(k:string)=>held.delete(k),dispose:()=>model?.dispose()};
}
