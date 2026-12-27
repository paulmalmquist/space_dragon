import { SHAPES, type Shape, type SpaceBlocks, type MissionAction } from '../game/space-blocks';
import '../shape-board.css';

// One path for the recess, the trace and the block. Colour never gives away a match.
const blocks:Shape[] = ['square','star','circle','triangle'];
const paint:Record<Shape,string> = {
  circle:'#f78c63', square:'#69cfec', triangle:'#f5c553', star:'#c796eb',
};
const paths:Record<Shape,string> = {
  circle:'M32 10a22 22 0 1 1 0 44a22 22 0 1 1 0-44Z',
  square:'M15 11H49Q53 11 53 15V49Q53 53 49 53H15Q11 53 11 49V15Q11 11 15 11Z',
  triangle:'M29 10Q32 5 35 10L57 49Q59 53 54 53H10Q5 53 7 49Z',
  star:'M32 6L40 23L58 25L45 38L48 56L32 47L16 56L19 38L6 25L24 23Z',
};

function piece(shape:Shape, kind:'block'|'slot') {
  const d=paths[shape];
  const id=kind+'-'+shape;
  return `<button type="button" id="${id}" class="sb-${kind}" style="--sb-color:${paint[shape]}" aria-label="${shape} ${kind}">
    <svg viewBox="0 0 64 64" aria-hidden="true" stroke-linejoin="round" stroke-linecap="round">
      <path class="sb-well" d="${d}"/>
      <path class="sb-trace" d="${d}" pathLength="100"/>
      <g class="sb-piece">
        <path class="sb-side" d="${d}" transform="translate(0 4)"/>
        <path class="sb-face" d="${d}"/>
        <path class="sb-rim" d="${d}" pathLength="100"/>
        <path class="sb-spark" d="M47 2Q48 12 56 12Q48 13 47 22Q46 13 38 12Q46 12 47 2Z"/>
      </g>
    </svg>
  </button>`;
}

/** Local cursor and held piece are transient. Only the mission reducer can
 * place a block, record help or leave the challenge. */
export function createShapeBoard(root:HTMLElement,dispatch:(action:MissionAction)=>void,say:(s:string)=>void) {
  root.hidden=true;
  root.setAttribute('role','group');
  root.setAttribute('aria-label','Match the blocks to the outlines');
  root.innerHTML=`
    <div class="sb-slots" role="group" aria-label="Outlines">
      ${SHAPES.map(shape=>piece(shape,'slot')).join('')}
      <svg id="slot-symbol" role="img" aria-label="Missing symbol" viewBox="0 0 64 64" fill="none" stroke="currentColor" stroke-width="2">
        <path d="M32 9L53 32L32 55L11 32Z" stroke-dasharray="5 4"/>
        <path d="M32 24L39 32L32 40L25 32Z"/>
      </svg>
    </div>
    <div class="sb-tray" role="group" aria-label="Blocks">
      ${blocks.map(shape=>piece(shape,'block')).join('')}
      <button type="button" id="block-cancel" aria-label="Back to the classroom" title="Back to the classroom">
        <svg viewBox="0 0 32 32" fill="none" stroke="currentColor" stroke-width="2.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path d="M12 6L5 13L12 20M6 13H20A6.5 6.5 0 0 1 20 26H15"/>
        </svg>
      </button>
    </div>`;
  const button=(id:string)=>root.querySelector<HTMLButtonElement>('#'+id)!;
  const keys=SHAPES.map(shape=>({shape,block:button('block-'+shape),slot:button('slot-'+shape)}));
  let mission:SpaceBlocks|null=null;
  let held:Shape|null=null;
  let cursor:Shape=blocks[0];
  let target:Shape=SHAPES[0];
  const available=(shape:Shape)=>!mission?.placed.includes(shape);
  const level=()=>mission?.shapeHints[target] ?? 0;
  const joint=()=>level()>=4;

  function prompt() {
    if(joint()) return 'Luna and Lyla can carry it together. Give it a tap!';
    if(held) return 'Where does this block fit? Pick an outline.';
    if(level()===3) return 'Watch the wiggling block. Where does it fit?';
    if(level()===2) return 'Try the bright block.';
    return 'Find the block that fits this shape.';
  }

  function draw() {
    for(const {shape,block,slot} of keys) {
      const placed=!available(shape);
      const focus=shape===target;
      block.disabled=slot.disabled=placed;
      block.setAttribute('aria-pressed',String(shape===held));
      block.classList.toggle('sb-cursor',!held && shape===cursor);
      block.classList.toggle('sb-dim',level()>=2 && !focus && shape!==held);
      block.classList.toggle('sb-wiggle',level()>=3 && focus);
      block.classList.toggle('sb-joint',joint() && focus);
      slot.classList.toggle('sb-target',focus);
      slot.classList.toggle('sb-cursor',!!held && focus);
      slot.classList.toggle('sb-hint',level()>=1 && focus);
      slot.setAttribute('aria-current',String(focus));
    }
  }

  function show(next:SpaceBlocks|null) {
    const previous=mission;
    mission=next?.stage==='sort'?next:null;
    root.hidden=!mission;
    if(!mission) {
      held=null;
      return;
    }
    for(const {shape,slot,block} of keys) {
      const fresh=!!previous && !previous.placed.includes(shape) && !available(shape);
      slot.classList.toggle('sb-fitted',fresh);
      block.classList.remove('sb-return');
    }
    if(!previous || (held && !available(held))) held=null;
    if(!previous || !available(cursor)) cursor=blocks.find(available)!;
    if(!previous || !available(target) || mission.hintShape!==previous.hintShape)
      target=mission.hintShape ?? SHAPES.find(available)!;
    if(joint()) { held=null; cursor=target; }
    draw();
  }

  function step(direction:number) {
    if(!mission || !direction || joint()) return;
    const row=(held ? SHAPES : blocks).filter(available);
    const i=row.indexOf(held?target:cursor);
    const next=row[(i+Math.sign(direction)+row.length)%row.length];
    if(held) target=next;
    else cursor=next;
    draw();
  }

  function placeTogether() {
    dispatch({type:'assist',slot:target,from:'sort'});
  }

  function pick(shape:Shape) {
    if(!mission || !available(shape)) return;
    if(joint() && shape===target) return placeTogether();
    cursor=shape;
    held=held===shape ? null : shape;
    button('block-'+shape).classList.remove('sb-return');
    draw();
    say(prompt());
  }

  function fit(shape:Shape) {
    if(!mission || !available(shape)) return;
    if(joint() && shape===target) return placeTogether();
    target=shape;
    if(!held) {
      if(joint()) cursor=target;
      draw();
      say(prompt());
      return;
    }
    const block=held;
    held=null;
    if(block===shape) {
      dispatch({type:'place',block,slot:shape});
      return;
    }
    // A miss is purely visual. The board never sends it to the save layer.
    button('block-'+block).classList.add('sb-return');
    draw();
    say('Try another fit.');
  }

  function act() {
    if(!mission) return;
    if(joint()) placeTogether();
    else if(held) fit(target);
    else pick(cursor);
  }

  function help() {
    if(!mission) return;
    if(joint()) return placeTogether();
    held=null;
    dispatch({type:'help',slot:target});
  }

  function onClick(element:HTMLButtonElement,action:()=>void) {
    element.onclick=()=>{
      if(!mission || element.disabled) return;
      action();
      root.ownerDocument.getElementById('action')?.focus({preventScroll:true});
    };
  }
  for(const {shape,slot,block} of keys) {
    onClick(block,()=>pick(shape));
    onClick(slot,()=>fit(shape));
  }
  onClick(button('block-cancel'),()=>dispatch({type:'cancel'}));
  return {show,step,act,help,prompt,label:()=>joint()?'Together':held?'Place block':'Pick up'};
}
