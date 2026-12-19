import { createShapeBoard } from './shape-board';
import { advanceMission, startMission, type MissionStage, type SpaceBlocks, type MissionAction } from '../game/space-blocks';
import type { createFirstContact } from '../game/scene';
import type { createHomeWalk } from './home-walk';
import { createStage } from '../game/assembly/stage';
import { createChimes } from '../game/assembly/music';
import '../assembly.css';

const beats:Record<MissionStage,[string,string,string,string,'luna'|'lyla']>={
  arrive:['Space Blocks','The signal is inside the cubby. Let’s match the blocks to open it.','Find the shapes','◇','lyla'],
  sort:['A place for every block','','','▣','lyla'],
  cubby:['The door is stuck!','Luna, can you pull it free with your goo?','Unstick','✦','luna'],
  ramp:['A shiny little thief','The robot took our part! Luna, give Lyla a ride up the slide.','Ride together','↗','luna'],
  scan:['Slide and Spy','Lyla, scan inside the tube. Where did it hide?','Sky Scan','◎','lyla'],
  slip:['There it goes!','Luna, put a little goo in front of the robot.','Splat','✦','luna'],
  catch:['A soft landing','Lyla, catch the robot in the sand so it can let go.','Catch','⊹','lyla'],
  piece:['It dropped something','Scan the shiny piece before we take it home.','Scan the piece','◇','lyla'],
  carry:['Assembly Module','We found the first part of the dragon. Let’s take it home.','Head home','⌂','luna'],
  install:['A perfect fit','Put the part into the glowing space on the Core.','Install part','◇','luna'],
  complete:['The first note','The Builder Bugs are awake. One note of the signal is back.','Explore home','♫','lyla'],
};

export function createAssemblyUI(view:ReturnType<typeof createFirstContact>|undefined,home:ReturnType<typeof createHomeWalk>,
  save:(next:SpaceBlocks)=>void,say:(s:string)=>void,still:()=>boolean,resume:()=>void) {
  const $=(id:string)=>document.getElementById(id)!;
  const stage=view&&createStage(view.engine);
  const music=createChimes();
  let mission:SpaceBlocks|undefined,active:'luna'|'lyla'='luna',paused=false,porch=false,restored=false;
  const board=createShapeBoard($('block-puzzle'),dispatch,s=>{
    $('action-text').textContent=board.label();say(s);
  });
  const focus=()=>$('action').focus({preventScroll:true});
  const sound=(enabled:boolean)=>{if(enabled)music.unlock();music.mute(!enabled||paused);};
  function dispatch(a:MissionAction){
    if(!mission||paused||home.active())return;
    const prev=mission, next=advanceMission(prev,a);
    if(next===prev)return;
    const cues= {ramp:'lift',scan:'hop',slip:'scan',catch:'slip',piece:'catch',carry:'found',install:'home',complete:'install'} as const;
    if(next.placed.length>prev.placed.length)music.cue('place');
    else if(prev.stage!==next.stage&&next.stage in cues)music.cue(cues[next.stage as keyof typeof cues]);
    save(next);
  }
  function homeTrip(){
    if(!mission||home.active())return;
    const returning=mission.stage==='install';
    if(returning)say('Walk to the gold signal on the porch. Press Space to go together.');
    home.open(returning,()=>{
      porch=true;
      if(!mission)return;
      show(mission,false,false);focus();say(beats[mission.stage][1]);
    });
  }
  function act(){
    if(paused)return;
    if(!mission){save(startMission());return;}
    if(mission.stage==='sort'){board.act();return;}
    if(mission.stage==='complete'){homeTrip();return;}
    dispatch({type:'act',from:mission.stage});
  }
  function help(){
    if(!mission||paused)return;
    if(mission.stage==='sort')board.help();
    else if(mission.hint>=2)act();
    else dispatch({type:'help'});
  }
  function point(direction:number){
    if(!mission||paused)return;
    if(mission.stage==='sort'){board.step(direction);return;}
    active=active==='luna'?'lyla':'luna';
    updatePartner();
  }
  function updatePartner(){
    $('sister-switch').textContent=active==='luna'?'Luna  ⇄  Lyla':'Lyla  ⇄  Luna';
    $('sister-switch').dataset.lead=active;
  }
  function show(m:SpaceBlocks,fromSave:boolean,enterHome=true) {
    const previous=mission?.stage;
    if(m.stage!==previous){
      active=beats[m.stage][4];restored=fromSave;
      if(m.stage!=='install')porch=false;
    }
    mission=m;
    const [title,prompt,label,icon]=beats[m.stage],sorting=m.stage==='sort';
    const reunion=m.stage==='install'||m.stage==='complete';
    document.body.dataset.mission=m.stage;
    $('town-map').hidden=true;
    $('chapter').textContent=sorting?'SPACE BLOCKS  /  '+m.placed.length+' OF 4':
      m.stage==='complete'?'ASSEMBLY INSTALLED  /  SOS 01':'MISSION 01  /  SPACE BLOCKS';
    $('location').textContent=reunion?'HOME · REAR PORCH':
      ['arrive','sort','cubby'].includes(m.stage)?'PRESCHOOL · CLASSROOM':'PRESCHOOL · PLAYGROUND';
    $('story-title').textContent=title;
    $('sister-switch').hidden=sorting||reunion||m.stage==='carry';
    $('block-support').hidden=!sorting;
    $('help').hidden=m.stage==='complete';
    $('help-ladder').hidden=true;
    $('action-icon').textContent=icon;
    board.show(m);updatePartner();
    $('action-text').textContent=sorting?board.label():label;
    $('controls-legend').textContent=sorting?'ARROWS · CHOOSE   SPACE · PICK OR PLACE   F1 · HELP   ESC · PAUSE':
      'SPACE / ENTER · ACTION   L · CALL PARTNER   H · LISTEN   F1 · HELP   ESC · PAUSE';
    if(view&&stage){
      if(reunion&&previous!=='complete'&&previous!=='install')view.setVisualShot('lanai');
      view.setRenderer(dt=>stage.draw(m.stage,m.placed.length,active,dt,still(),restored,view.drawBackdrop));
    }
    if(enterHome&&m.stage==='install'&&!porch&&!home.active())homeTrip();
    return sorting?board.prompt():m.hint>0?prompt+' Press Space or tap '+label+'.':prompt;
  }
  function clear(){
    if(!mission)return;
    mission=undefined;porch=false;board.show(null);
    $('block-support').hidden=$('sister-switch').hidden=true;
    delete document.body.dataset.mission;
    stage?.reset();view?.setRenderer(null);view?.setVisualShot(null);
  }
  for(const type of ['assist','skip'] as const){
    $('block-'+type).onclick=()=>{if(mission?.stage==='sort'&&paused){resume();dispatch({type,from:'sort'});}};
  }
  $('sister-switch').onclick=()=>{point(1);focus();};
  return {act,help,point,show,clear,sound, pause(value:boolean,enabled:boolean){
    paused=value;music.mute(value||!enabled);
  },dispose(){music.mute(true);stage?.dispose();}};
}
