/** Furniture and finishes are art direction. All dimensions are feet. Keep the
 * sketch, collision and room anchors in blueprint.ts independent of rendering. */
import { shells, garage, porch, entry, furnishings, secondaryBlockers, walls, roomSpots, spawn, stairs, goal } from './blueprint.ts';
import type { Point, Level } from './blueprint.ts';

const dot = ([x,d]:Point) => ({x,d});
const cream='#fff1d9', white='#f7f4ee', brass='#d8a357', teak='#a96941', oak='#ce9866',
  walnut='#653e30', slate='#273747', ink='#172430', steel='#879ba5', sage='#648e84', marine='#216475';
type Kind = 'box'|'cylinder'|'ball';
export type Part = {kind:Kind,color:string,x:number,y:number,d:number,w:number,h:number,l:number,yaw:number};
const round = (x:number)=>Math.round(x*1000)/1000;
function makeFloor(level:Level) {
  const parts:Part[]=[];
  function form(kind:Kind,color:string,x:number,d:number,w:number,l:number,h:number,base=0,yaw=0) {
    parts.push({kind,color,x:round(x),d:round(d),w:round(w),l:round(l),h:round(h),y:round(base+h/2),yaw:round(yaw)});
  }
  const box=form.bind(null,'box'), oval=form.bind(null,'ball');
  const disc=(color:string,x:number,d:number,w:number,h:number,base=0)=>form('cylinder',color,x,d,w,w,h,base);
  function beam(color:string,[x,d]:Point,[a,b]:Point,width:number,height:number,base=0) {
    box(color,(x+a)/2,(d+b)/2,Math.hypot(a-x,b-d),width,height,base,Math.atan2(b-d,a-x)*180/Math.PI);
  }
  function slab(x:number,d:number,a:number,b:number,top:string) {
    const w=a-x,l=b-d,cx=x+w/2,cd=d+l/2;
    box('#435766',cx,cd,w,l,.86,-1.04);
    box(top,cx,cd,w,l,.18,-.18);
  }
  if (!level) {
    slab(0,0,16,21,'#e5dbcb'); slab(0,21,28,41,'#e5dbcb');
    slab(8,41,28,60,'#a5b3b5'); slab(16,8,38,21,'#b48c72');
    // Diagonal threshold is a division in the finishes, not a square wall.
    box('#c9b99e',4,39,8,4,.025); box('#c9b99e',2.5,35.5,5,3,.025);
    for(let i=0;i<24;i++) box('#c9b99e',5+(i+.5)/8,35.5+(i+.5)/16,.125,3-(i+.5)/8,.025);
    for(let d=8.6;d<21;d+=.85) box('#99755e',27,d,22,.035,.012);
    for(let d=2;d<41;d+=2) box('#c8bcae',d<21?8:14,d,d<21?16:28,.026,.008);
    for(let x=2;x<28;x+=2) box('#c8bcae',x,x<16?20.5:31,.026,x<16?41:20,.008);
    for (const [x,d] of [[16.25,8.25],[37.75,8.25],[37.75,20.75],[.34,40.65]]) {
      box(cream,x,d,.55,.55,2.6); box(white,x,d,.7,.7,.15,2.6);
    }
    box('#ccd3d1',18,59.9,16,.21,1.05);
    for(let i=0;i<8;i++)box('#6b7b85',11+2*i,59.9,1.65,.15,.046,1.05);
  } else {
    slab(0,0,16,21,'#d0ae8c');slab(0,21,28,33,'#d0ae8c');slab(0,33,19,39,'#d0ae8c');
    slab(0,39,28,41,'#d0ae8c');slab(8,41,28,51,'#d0ae8c');
    for(let d=1;d<51;d++) {
      const x=d>41?8:0,a=d<=21?16:d>33&&d<39?19:28;
      box('#bc997a',(x+a)/2,d,a-x,.022,.009);
    }
    box('#c8d9d6',5,16,10,10,.018);box('#c8d9d6',22.5,27,11,12,.018);
  }
  // Short walls with cut caps, skirting and a continuous lower shadow line.
  for (const [a,b] of walls[level]) {
    if(!level&&((a[1]===8&&b[1]===8)||a[0]===38||(a[0]===0&&a[1]>=34)||(a[1]===60&&b[1]===60))) {beam(slate,a,b,.2,.22);continue;}
    beam('#d7c9b1',a,b,.43,2.35);beam('#fffaed',a,b,.48,.11,2.35);
    beam('#f6eee2',a,b,.5,.24);
  }
  const treads:number[]=[];
  for(let i=0;i<11;i++) {
    const d=34.5+i*.56, y=(level?10-i:i)*.16;
    treads.push(parts.length);
    box(teak,15.5,d,3,.57,y+.12);
    box(oak,15.5,d-.24,3,.1,.045,y+.12);
    for(const x of [14,17]) box(slate,x,d,.067,.068,.95,y);
  }
  for(const x of [14,17]) {
    for(let i=0;i<11;i++)box(walnut,x,34.5+i*.56,.13,.575,.14,(level?10-i:i)*.16+.92);
  }
  function rug(x:number,d:number,w:number,l:number,c:string) {
    box(c,x,d,w,l,.034,.02);
    for(const side of [-1,1]) {
      box(cream,x+side*(w/2-.16),d,.045,l-.35,.009,.054);
      box(cream,x,d+side*(l/2-.16),w-.32,.045,.009,.054);
      for (let i=0;i<10;i++)box(cream,x-w*.43+w*.095*i,d+side*l/2,.09,.22,.018,.03);
    }
  }
  function plant(x:number,d:number,y=0,s=1) {
    disc('#b46447',x,d,.92*s,.78*s,y);
    disc('#e1946b',x,d,s,.14*s,y+.65*s);
    for(let i=0;i<7;i++) {
      const a=i*2.4;
      oval(['#267767','#619451','#9fb65b'][i%3],x+Math.cos(a)*.48*s,d+Math.sin(a)*.48*s,.96*s,.44*s,(1.15+i*.1)*s,y+.69*s,a*180/Math.PI);
    }
  }
  function seat(x:number,d:number,side:number) {
    box(walnut,x,d,1.1,1.23,1.1);box('#547474',x,d,1.3,1.36,.22,1.1);
    box(walnut,x+side*.58,d,.13,1.3,1.4,1.28);
  }
  function table(x:number,d:number,w:number,l:number,roundTop=false) {
    for (const s of [-1,1]) for (const t of [-1,1]) box(walnut,x+s*(w/2-.3),d+t*(l/2-.4),.15,.15,2.3);
    if(roundTop)form('cylinder',oak,x,d,w,l,.22,2.3);
    else box(teak,x,d,w,l,.24,2.3);
    plant(x,d,2.54,.39);
    for (const s of [-1,1]) for(const t of (roundTop?[0]:[-2,0,2])) {
      disc(white,x+s*(w/2-.64),d+t,.76,.06,2.54);disc('#ede3cf',x+s*(w/2-.64),d+t,.57,.035,2.60);
      seat(x+s*(w/2+.41),d+t,s);
    }
  }
  function couch(x:number,d:number,w:number,l:number,vertical:boolean) {
    const n=vertical?2:3,c=(vertical?l:w)/n;
    box('#8b8178',x,d,w,l,.92);box('#b8ac9b',vertical?x-w/2+.25:x,vertical?d:d+l/2-.25,vertical?.58:w,vertical?l:.57,2.32);
    for(let i=0;i<n;i++) {
      const a=(i-(n-1)/2)*c;
      box('#e3d5c9',vertical?x+.2:x+a,vertical?d+a:d-.2,vertical?w-.46:c-.06,vertical?c-.06:l-.46,.52,.92);
      if(i!==1||n===2) box(i===0?marine:brass,vertical?x:x+a,vertical?d+a:d+.28,1,.93,.46,1.44,13-i*17);
    }
  }
  function bath(x:number,d:number,w:number,double=false) {
    box(sage,x,d,w,1.72,2.55);box(white,x,d,w+.08,1.8,.19,2.55);
    for(const cx of double?[x-w/4,x+w/4]:[x]){
      oval('#adc3c8',cx,d,1.52,1.11,.18,2.68);disc(steel,cx+.6,d,.14,.34,2.73);
    }
  }
  function wc(x:number,d:number) {
    box(white,x,d+.73,1.45,.52,1.98);
    oval(white,x,d,1.42,1.85,1.5);oval('#d3dbdb',x,d,1.15,1.59,.14,1.4);
  }
  function bed(x:number,d:number,w:number,l:number,c:string) {
    rug(x,d+.4,w+1.48,l+.56,c);
    box(walnut,x,d,w,l,.7,.07);box(walnut,x,d-l/2,w+.11,.23,2.45);
    box(white,x,d,w-.05,l-.06,.64,.77);
    box(c,x,d+.97,w+.06,l-1.94,.24,1.41);box(cream,x,d-.72,w+.08,.57,.12,1.65);
    box('#f2ddc1',x,d+l/2-.77,w+.1,.88,.07,1.65);
    for(const side of [-1,1]) oval(cream,x+side*w*.23,d-l/2+1,w*.49,1.38,.57,1.4,side*6);
  }
  // Derive the larger pieces directly from the navigation footprints.
  furnishings[level].forEach(([x1,d1,x2,d2],i)=>{
    const x=(x1+x2)/2,d=(d1+d2)/2,w=x2-x1,l=d2-d1;
    if (level) {
      if(i===0||i===4||i===5)bed(x,d,w,l,i===0?marine:i===4?'#c7737b':'#687cae');
      if(i===1){box(white,x,d,w,l,1.7);oval('#9ecbcc',x,d,w-.26,l-.32,.14,1.65);disc(steel,x,d-2.7,.23,.24,1.72);}
      if(i===2)couch(x,d,w,l,true);
      if(i===3)bath(x,d,w);
      return;
    }
    if(i===0||i===3)table(x,d,w,l,i===0);
    if(i===1||i===2){
      box('#76503c',x,d,w-.12,l-.1,2.66);box('#f7efe4',x,d,w,l,.17,2.66);
      for(let j=0;j<Math.floor(l/2);j++){
        const z=d1+1+j*2;
        box(teak,x+w/2-.04,z,.08,1.92,2.3,.23);box(brass,x+w/2+.02,z,.1,.54,.09,2.22);
      }
      if(i===1){
        box(ink,x,d,2,2.35,.05,2.83);
        for(const a of [-.5,.5])for(const b of [-.51,.51]){
          disc(steel,x+a,d+b,.76,.045,2.89);disc(ink,x+a,d+b,.62,.025,2.94);
        }
        box(steel,x,d2-1.36,w,2.61,4.3);
        box('#c0d3d8',x+w/2,d2-1.36,.12,2.61,4.1,.18);
        box(ink,x+w/2+.07,d2-1.36,.08,.034,4,.2);
        plant(x,d1+.96,2.83,.66);
      } else {
        box(steel,x,d+.6,1.65,2,.035,2.83);box('#4e6d73',x,d+.6,1.37,1.78,.025,2.865);
        disc(steel,x-.95,d+.6,.15,.73,2.85);
        disc(teak,x,d-1.86,1.3,.13,2.84);
        for(let j=0;j<5;j++)oval(j%2?'#da4631':'#ffab31',x+.39*Math.cos(j*1.24),d-1.86+.39*Math.sin(j*1.24),.44,.44,.44,2.96);
      }
    }
    if(i===4)couch(x,d,w,l,false);
    if(i===5) {
      rug(x,d+.73,9.44,6.3,'#658589');
      box(walnut,x,d,w-.24,l-.24,1.06,.06);box(oak,x,d,w,l,.16,1.12);
      plant(x+1,d,1.28,.39);box('#bf543c',x-1,d,1,.76,.11,1.28,9);box(cream,x-1,d,.93,.72,.05,1.39,9);
    }
    if(i===6) {
      // Keep the back of the console inside the wall trim. A pedestal bridges the screen gap.
      box(slate,x-.13,d,w-.46,l-.28,2.27);box(oak,x-.13,d,w-.26,l,.16,2.27);
      box(ink,x+.35,d,.42,1,.06,2.43);box(ink,x+.35,d,.14,.42,.19,2.49);
      box(ink,x+.35,d,.2,3.4,1.82,2.68);box('#4db9cd',x+.235,d,.03,3.2,1.64,2.77);
      box(slate,x-.42,d,.58,1.59,.08,2.43);
      for(let j=0;j<8;j++)box(steel,x-.42,d-.7+j*.2,.5,.04,.035,2.51);
      seat(x-1.48,d,-1);
    }
    if(i===7)bath(x,d,w);
  });
  if(!level) {
    wc(22.5,35.2);
    plant(14.33,1.62);plant(1.35,32.1);plant(3,38.5);plant(36,9.86,0,1.28);plant(36,19.26);
    // Warm lights along the sliding door tracks and the angled threshold.
    beam('#64b6c1',[16,8.5],[16,14],.26,.046);
    beam('#64b6c1',[19,21],[25,21],.26,.046);
    beam(teak,[5,34],[8,37],.36,.06);
    box('#347d80',8.75,32.42,3.34,1.67,.05,.015,45);
    // Patio chairs, tool bench and two small garage bikes.
    for(const x of [21,24,31,34]) {
      box(walnut,x,10.3,2,2,.83);box('#f0dcbd',x,10.3,2.1,2,.27,.83);
      box('#35737c',x,9.44,2.1,.35,1.32,1.1);
    }
    box(slate,22.6,42.26,8,1.85,2.46);box(teak,22.6,42.26,8,1.85,.17,2.46);
    for(let i=0;i<6;i++)box(i%2?steel:brass,20+i*.65,42.3,.27,.86,.15,2.63,i*4-12);
    for (const [x,d,c] of [[10,48,'#e2694d'],[10,53,'#327898']] as const) {
      for(const j of [-1,1]){
        oval(ink,x,d+j*1.34,.24,1.87,1.87); oval(steel,x,d+j*1.34,.25,1.5,1.5,.18);
      }
      box(c,x,d,.24,2.91,.35,1.33);box(c,x,d-1.31,.16,.22,1.56,1);
      box(ink,x,d-1.33,1.77,.18,.13,2.52);box(ink,x,d+.51,.42,.92,.25,2.02);
    }
    for(const x of [14,22])box('#efd690',x,51,.11,12,.02);
    // The cutaway wall stops at 2.46 ft. Keep the checked mounting panel behind the TV.
    box('#93989a',0,5.2,.43,4.2,3.34,2.46);
    for(let i=0;i<6;i++)for(let j=0;j<5;j++)if((i+j)%2===0)
      box('#bdc0bf',.22,3.45+i*.7,.01,.7,.66,2.48+j*.66);
    box(cream,0,5.2,.48,4.2,.11,5.8);
    box(ink,.255,5.2,.08,1.3,.75,4.2);
    box(ink,.345,5.2,.1,3.1,1.8,3.7);box('#4db9cd',.405,5.2,.02,2.9,1.62,3.79);
  } else {
    plant(14.3,1.8);plant(14.26,23.1);plant(9.91,48);
    wc(9.05,16.05);wc(25.62,31.21);bath(6.75,19.84,5.5,true);
    // Inside the original footprints, allow 0.25 ft for the wall skirting.
    // Bedroom work corner, solid end panels and a stand for the monitor.
    for(const d of [3.4,7.8])box(walnut,14.82,d,1.68,.14,2.45);
    box(oak,14.82,5.6,1.84,4.8,.12,2.45);
    box(ink,15.35,5.6,.54,.84,.06,2.57);box(ink,15.35,5.6,.1,.24,.27,2.63);
    box(ink,15.35,5.6,.1,2.2,1.3,2.9);box('#4db9cd',15.29,5.6,.02,2,1.15,2.98);
    box(slate,14.48,5.6,.42,1.35,.06,2.57);

    // Two closet rods anchored into full-height ends, shallow shelf behind them.
    for(const d of [11.35,14.65])box(cream,9.06,d,1.32,.14,5.6);
    for(const y of [2.4,4.6])box(steel,8.85,13,.08,3.16,.08,y);
    box(white,9.36,13,.72,3.44,.1,5.6);

    // Loft homework desk with open bookcase supported by both gables.
    for(const x of [5.08,10.92])box(white,x,29.26,.16,.92,5.55);
    box(oak,8,29.26,5.68,.92,.12,2.45);
    box(white,8,29.43,5.68,.58,.1,4.3);box(white,8,29.43,6,.58,.1,5.55);
    for(let i=0;i<6;i++)box([marine,brass,teak][i%3],5.38+i*.19,29.43,.17,.45,.8+.09*(i%3),4.4);

    // The bifolds are open against the jambs, below the cutaway caps.
    for(const d of [28.15,31.85]) {
      box(cream,17.5,d,.94,.15,2.32);
      for(let i=0;i<10;i++)box(white,17.5,d,.78,.22,.09,.17+i*.21);
    }
    // Stack the two laundry units clear of both cut walls.
    for(const y of [0,2.75]){
      box(white,22.04,29.34,1.38,2.08,2.75,y);
      box(steel,21.33,29.34,.04,1.94,.33,y+2.2);
      oval(steel,21.34,29.34,.17,1.55,1.55,y+.35);
      oval(ink,21.3,29.34,.16,1.25,1.25,y+.5);
    }
    rug(7.5,25,5.85,6.77,marine);
    disc(teak,7.64,24.2,2.95,1.19);plant(7.64,24.2,1.19,.58);
    // Kids' tub against the far wall, inside both strips of skirting.
    box(white,26.62,23.9,2.2,5.2,1.7);oval('#9ecbcc',26.62,23.9,1.94,4.88,.14,1.65);
    for(const [x,d] of [[6.55,2.12],[5.36,33.76],[22.02,43.18]]){
      box(teak,x,d,1.46,1.46,1.55);disc(brass,x,d,.36,.68,1.55);disc(cream,x,d,.95,.65,2.23);
    }
  }
  return {parts,treads,polygons:(level?[shells[1]]:[shells[0],garage,entry,porch]).map(p=>({points:p.map(dot)})),
    walls:walls[level].map(([a,b])=>({a:dot(a),b:dot(b)})),
    furnishings:[...furnishings[level],...secondaryBlockers[level]].map(([x1,d1,x2,d2])=>({x1,d1,x2,d2})),
    rooms:roomSpots[level].map(({name,at,areas})=>({
      name,at:dot(at),areas:areas.map(([x1,d1,x2,d2])=>({x1,d1,x2,d2}))
    })),stairs:dot(stairs[level])};
}
export function createHomePlan() {
  return {floors:[makeFloor(0),makeFloor(1)],spawn:dot(spawn),goal:dot(goal)};
}
