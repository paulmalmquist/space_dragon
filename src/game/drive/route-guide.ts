import { drivewayLine, exitLineIndex } from './driveway.ts';
import { NEIGHBORHOOD_ROUTE, ROUTE, lanePoseAt, pointAtDistance, recommendedSpeedAt, routeLabelAt } from './route.ts';
import type { RouteSample } from './route.ts';
import type { DriveState } from './simulation.ts';
import { TRAFFIC_SIGNALS, signalPhase } from './traffic.ts';

export type GuideAction = 'left' | 'right' | 'around' | 'home';
export interface TurnGuide {
  action: GuideAction;
  street: string;
  distance: number;
  index: number;
  instruction: string;
}

export const roadName = (s: number) => {
  const street = routeLabelAt(s);
  return street === 'Invented return connector' ? 'Home connector' : street;
};

/** Short countdowns must never round to "0 ft" before the actual bend. */
export function distanceLabel(metres: number) {
  const feet = metres / .3048;
  if (feet >= 1000) return (feet / 5280).toFixed(1) + ' mi';
  const step = feet >= 250 ? 50 : feet >= 100 ? 10 : 5;
  return Math.max(step, Math.round(feet / step) * step) + ' ft';
}

/** Hold the cue through the whole turn. Both streets change inside the same
 * route section on the way out of the neighborhood, so use the exit span. */
export function turnGuide(s: number): TurnGuide {
  const index = ROUTE.turns.findIndex(turn => s < (turn.exitS ?? turn.s));
  const turn = ROUTE.turns[index];
  if (!turn) return { index, action: 'home', street: 'Starpass Court',
    instruction: 'Straight home', distance: ROUTE.length - s };
  const distance = Math.max(0, (turn.approachS ?? turn.s) - s);
  const action = turn.id === 'starpass-turnaround' ? 'around' : turn.direction;
  const command = action === 'around' ? 'Circle left' : action === 'right' ? 'Right' : 'Left';
  return {
    index, action, distance,
    instruction: distance > 1.5 ? command + ' in ' + distanceLabel(distance) : command + ' now',
    street: roadName((turn.exitS ?? turn.s) + .25),
  };
}

/** Use the simulation's last authoritative route coordinate, including the
 * preferred path through the shared road home. No second nearest-road scan. */
export function driveFeedback(state: DriveState, elapsed: number, slide: boolean) {
  const p = pointAtDistance(state.routeS);
  const road = ROUTE.sections[p.sectionIndex];
  const offset = (state.x - p.x) * Math.cos(p.yaw) - (state.z - p.z) * Math.sin(p.yaw);
  const halfWidth = road.lanes * road.laneWidth + road.medianWidth / 2;
  if (state.stuckSeconds > .55) return 'Stuck? R resets the car';
  if (state.bonkSeconds > 0) return 'Give yourself room';
  if (state.speed < -.2) return 'Reversing';
  if (Math.cos(state.yaw - p.yaw) < -.45) return 'Wrong way · R to reset';
  if (Math.abs(offset) > halfWidth + .35) return 'Return to the road';
  const signal = TRAFFIC_SIGNALS.find(item => item.s >= p.s && item.s - p.s <= Math.max(32,state.speed*4));
  if (signal) {
    const phase = signalPhase(signal, elapsed);
    if (phase === 'red') return 'Stop for red';
    if (phase === 'amber') return 'Light changing';
  }
  if (slide && state.speed > 1) return 'Sliding';
  const lookAhead = Math.max(0,state.speed)*1.75;
  if (state.speed > recommendedSpeedAt(p.s + lookAhead) + 1.25) return 'Ease off the gas';
  return '';
}

/** Keep a neighborhood turn large enough to read. Widen the view on the
 * approach to the faster main roads without jumping at a section boundary. */
export function insetScale(s: number, speed: number) {
  const toTown = Math.min(s - ROUTE.sections[0].endS + 120, NEIGHBORHOOD_ROUTE.returnMappedStartS - s);
  const arterial = Math.min(1, Math.max(0, toTown/95));
  return (1.38 - .88*arterial) / (1 + Math.min(.85,Math.abs(speed)/26));
}

interface Point { x:number; z:number }
export interface InsetLand {
  streets: Point[][];
  lakes: Point[][];
  lots: Array<Point & {yaw:number}>;
}

/** Inset art is cached in world metres. Only the small gold guidance line
 * changes shape. The whole-loop overview has its own north-up camera. */
export function createInset(canvas: HTMLCanvasElement, land: InsetLand) {
  const context = canvas.getContext('2d');
  if (!context) return () => 0;
  const path = (points: readonly Point[]) => {
    const line = new Path2D();
    for (const p of points) line.lineTo(p.x, -p.z);
    return line;
  };
  const road = path(ROUTE.samples);
  const streets = new Path2D(), lakes = new Path2D(), houses = new Path2D();
  for (const points of land.streets) streets.addPath(path(points));
  for (const points of land.lakes) lakes.addPath(path(points));
  for (const lot of land.lots) {
    const dx = Math.cos(lot.yaw), dz = Math.sin(lot.yaw);
    for (const [x,z] of [[-5,-4],[5,-4],[5,4],[-5,4]]) {
      const X = lot.x + x*dx + z*dz, Y = -lot.z + x*dz - z*dx;
      if (x === -5 && z === -4) houses.moveTo(X,Y); else houses.lineTo(X,Y);
    }
    houses.closePath();
  }
  const signals = TRAFFIC_SIGNALS.map(signal => ({signal, position:lanePoseAt(signal.s)}));
  const marker = new Path2D('M0 -11L8 8L0 5L-8 8Z');
  const chevron = new Path2D('M-3 2L0 -1L3 2');
  // Fixed backing size (twice the reference size) keeps canvas text and
  // stroke widths stable without per-frame layout reads.
  const ctx = context;
  function stroke(p: Path2D, color: string, width: number) {
    ctx.strokeStyle = color; ctx.lineWidth = width; ctx.stroke(p);
  }
  function fill(p: Path2D, color: string) { ctx.fillStyle = color; ctx.fill(p); }
  let last = '', revision = 0;
  return (state: DriveState, elapsed: number, departing=false) => {
    const scale = insetScale(state.routeS,state.speed);
    const key = [departing,state.x.toFixed(2),state.z.toFixed(2),state.yaw.toFixed(3),scale.toFixed(2),state.routeS.toFixed(2),Math.floor(elapsed)].join('/');
    if (last === key) return revision;
    last = key;
    ctx.setTransform(canvas.width / 208,0,0,canvas.height / 140,0,0);
    ctx.clearRect(0,0,208,140);
    ctx.lineJoin = 'round'; ctx.lineCap = 'round';
    ctx.translate(104,94);
    ctx.save();
    ctx.rotate(-state.yaw);
    ctx.scale(scale,scale);
    ctx.translate(-state.x,state.z);
    fill(lakes,'#1a5772'); fill(houses,'#305257');
    stroke(streets,'#567175',6.6);
    stroke(road,'#132e35',13/scale);
    stroke(road,'#708587',11/scale);
    const ahead: RouteSample[] = [];
    if(departing){
      const start=exitLineIndex(state);
      for (const pt of drivewayLine.slice(start)) ahead.push({...pointAtDistance(18.9),...pt});
    }
    // End at home instead of drawing the outward and return routes on
    // top of one another in the cul-de-sac.
    const end = Math.min(state.routeS + 195/scale, ROUTE.length);
    const step = Math.max(2.5, 2.5/scale);
    for (let s=departing?19:state.routeS; s<end; s+=step) ahead.push(pointAtDistance(s));
    ahead.push(pointAtDistance(end));
    const line = path(ahead);
    stroke(line,'#243c41',7/scale);
    stroke(line,'#ffcf73',4.8/scale);
    for (let s=state.routeS+28/scale; s<end; s+=38/scale) {
      const p = pointAtDistance(s);
      ctx.save(); ctx.translate(p.x,-p.z); ctx.rotate(p.yaw); ctx.scale(1/scale,1/scale);
      stroke(chevron,'#284049',2.2); ctx.restore();
    }
    for (const {signal,position:p} of signals) {
      if (signal.s < state.routeS || signal.s > end) continue;
      const phase = signalPhase(signal,elapsed);
      ctx.beginPath(); ctx.arc(p.x,-p.z,4.2/scale,0,2*Math.PI);
      ctx.fillStyle = phase==='red' ? '#ff776b' : phase==='amber' ? '#ffad47' : '#72ebad';
      ctx.fill(); ctx.strokeStyle = '#112c32'; ctx.lineWidth = 2/scale; ctx.stroke();
    }
    ctx.restore();
    ctx.beginPath(); ctx.arc(0,0,16,0,2*Math.PI); ctx.fillStyle = '#89ece740'; ctx.fill();
    stroke(marker,'#123136',4); fill(marker,'#f9ffff');
    return ++revision;
  };
}
