import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import type { Scene } from '@babylonjs/core/scene';
import type { Material } from '@babylonjs/core/Materials/material';
import { FrontageForms, type Point } from '../world/frontage-forms';
import { createKit } from '../world/kit';
import { classroomLight } from './classroom-light';

const TAU = Math.PI * 2;
const birch = '#ffd19a', edge = '#bf8053', shadow = '#774630', cream = '#fff2d9', brass = '#ffc04b';
const teal = '#23868b', navy = '#153649', mint = '#78d9c1', coral = '#fd7056', lilac = '#af94e4';
const toys = [teal, coral, brass, mint, lilac, '#388cc0', '#de5363', '#a1c758'];
const shine = '#77f5fc';

/** Each batch becomes a single mesh. Only the moving parts have their own pivots. */
class Parts extends FrontageForms {
  build(scene: Scene, material: Material, name: string, parent: TransformNode) {
    const kit = createKit(scene);
    this.submit(scene, kit, material, 'world');
    const mesh = kit.finish().merged.world[0];
    mesh.unfreezeWorldMatrix();
    mesh.name = 'preschool.' + name;
    mesh.parent = parent;
    return mesh;
  }

  oval([x,y,z]: Point, [w,h,d]: Point, color: string, sides = 10, tint = 1) {
    const rows = Math.ceil(sides / 2);
    function ring(row: number): Point[] {
      const v = (row / rows - .5) * (Math.PI - .002);
      return Array.from({length: sides}, (_,i) => [
        x + w * Math.cos(i*TAU/sides) * Math.cos(v),
        y + h * Math.sin(v),
        z - d * Math.sin(i*TAU/sides) * Math.cos(v)
      ]);
    }
    let loop = ring(0);
    for(let i=1; i<=rows; i++) {
      const next = ring(i);
      this.extrusion(loop, next, color, false, tint);
      loop = next;
    }
  }

  // Grade-school blocks. Bevelled faces catch the light, even at child height.
  shape([x,y,z]: Point, r: number, sides: number, color: string, depth: number, angle = 0, tint = 1) {
    const start = Math.PI/2 + angle + (sides === 4 ? Math.PI/4 : 0);
    const contour = (s: number, Z: number): Point[] => Array.from({length:sides}, (_,i) => {
      const a = start + TAU*i/sides, radius = s * r * (sides === 10 && i%2 ? .49 : 1);
      return [x+Math.cos(a)*radius, y+Math.sin(a)*radius, Z];
    });
    const rim = contour(1, z-depth*.33), front = contour(.91,z-depth*.5), back = contour(1,z+depth*.5);
    this.extrusion(rim,back,color,false);
    this.extrusion(front,rim,color,false,1.13);
    for(let i=0;i<sides;i++) {
      const j = (i+1)%sides;
      this.face(color,[[x,y,z-depth*.5],front[j],front[i]], tint);
      this.face(color,[[x,y,z+depth*.5],back[i],back[j]]);
    }
  }
}

function courtyard(f: Parts) {
  f.box([-3,3,16],[30,12,.1],'#9ad9f9');
  f.box([-14,3,2],[.1,12,29],'#9ad9f9');
  f.box([-5,-.15,6],[22,.08,18],'#a2d871');
  for (const x of [-10,-6,-.5,5]) f.oval([x,3.5,14],[2.7,.53,.44],cream,10);
  for(const y of [.41, .98]) f.box([-5,y,7.84],[16,.099,.065],edge);
  for(let i=0; i<46; i++) {
    const x = -11 + i*.27;
    f.box([x,.53,7.73],[.224,1.28,.059],'#f9d8a5');
    f.shape([x,1.115,7.73],.129,3,'#f9d8a5',.06);
  }
  for(const [x,z,s] of [[-5.4,5,.86],[-2.1,8.63,.72],[-8.8,8.57,1.14],[-7.6,1.05,.97]]){
    f.bar([x,0,z],[x+.2,2.6*s,z],.155,'#8c5636',10,.09);
    for(let i=0;i<7;i++){
      const angle=i*2.4, dx=Math.sin(angle)*1.21*s, dz=Math.cos(angle)*1.19*s;
      const y=(2.93 + i*.19)*s;
      f.bar([x+.09,1.24*s,z],[x+dx,y,z+dz],.074,'#875030',7,.028);
      f.oval([x+dx,y,z+dz],[1.05*s,1.12*s,1.15*s],['#57995b','#76bb62','#b3d85a','#98d65c'][i%4],9);
    }
  }
  for(let i=0;i<14;i++)f.oval([-7+.55*i,.14,6.94],[.6,.3+Math.abs(Math.sin(i*9))*.44,.47],i%2?'#83bc4a':'#76aa50',7);
}

function architecture(f: Parts) {
  f.box([0,-.025,-1.6],[9.6,.05,9.6],birch);
  f.box([0,3.25,-1.6],[9.6,.1,9.6],cream);
  f.box([1.75,1.6,3.055],[6,3.2,.11],cream);
  f.box([4.805,1.6,-1.6],[.11,3.2,9.3],'#f8e8cf');
  f.box([4.735,.45,-1.6],[.035,.9,9.3],'#8ec8c1');
  f.box([4.696,.91,-1.6],[.09,.063,9.3],teal);
  f.box([-4.58,1.6,3.055],[.34,3.2,.11],cream);
  for(const [y,h] of [[.385,.77],[3.055,.29]]) {
    f.box([-2.83,y,3.055],[3.17,h,.11],cream);
    f.box([-4.805,y,-1.6],[.11,h,9.3],cream);
  }
  for(const x of [-4.43,-3.38,-2.32,-1.265]) {
    f.box([x,1.84,2.99],[.083,2.21,.139],cream);
    f.box([x,1.84,3.077],[.119,2.16,.03],teal);
  }
  f.box([-2.845,2.26,2.997],[3.2,.071,.123],cream);
  f.box([-2.845,.762,2.899],[3.37,.058,.34],birch);
  f.box([-2.845,.7,2.976],[3.28,.085,.098],edge);
  for(let i=0;i<9;i++)f.box([-4.765,1.84,2.9-i*1.13],[.116,2.16,.096],cream);
  for(const y of [.768,2.26,2.9])f.box([-4.765,y,-1.67],[.15,.075,9.34],y<1?birch:cream);
  for(const y of [.066,3.11]) {
    f.box([0,y,2.95],[9.54,.133,.112],y<1?edge:birch);
    for(const side of [-1,1])f.box([4.67*side,y,-1.71],[.13,.133,9.28],y<1?edge:birch);
  }
  for(const z of [-3.6,-1.88,-.16,1.56]) f.box([0,3.123,z],[9.51,.16,.17],birch);
  // Cork, frame and brass tacks around the class picture wall.
  for(const y of [1.075,2.665]) f.box([2.9375,y,2.967],[3.095,.069,.073],birch);
  for(const x of [1.425,4.45]) {
    f.box([x,1.87,2.967],[.069,1.528,.073],birch);
    for(const y of [1.075,2.665])f.bar([x,y,2.934],[x,y,2.92],.016,brass);
  }

  // Stitched bunting, hanging in two short curves between the rafters.
  for(const side of [-1,1]) {
    const cord = (t: number): Point => [4.66*side*t, 3.059-.29*Math.sin(t*Math.PI), 2.36-.61*t];
    for(let i=0; i<13; i++) {
      const a = cord(i/13), b = cord((i+1)/13);
      f.bar(a,b,.009,shadow,5);
      f.face(toys[(i*3+side+1)%8],[cord((i+.09)/13),cord((i+.91)/13),[(a[0]+b[0])*.5,(a[1]+b[1])*.5-.29,(a[2]+b[2])*.5-.026]]);
    }
    const x = side*2.68, z=.72, paint = side<0 ? coral : teal;
    f.bar([x,3.2,z],[x,2.792,z],.013,navy);
    f.bar([x,2.927,z],[x,2.828,z],.064,brass,16);
    f.bar([x,2.59,z],[x,2.836,z],.285,paint,32,.114);
    f.bar([x,2.574,z],[x,2.594,z],.287,brass,32);
    f.bar([x,2.563,z],[x,2.574,z],.264,cream,32);
    f.oval([x,2.561,z],[.128,.058,.128],'#ffe8bc',14,1.27);
    for(let i=0;i<15;i++){
      const a = TAU*i/15;
      f.oval([x+.247*Math.cos(a),2.642,z+.247*Math.sin(a)],[.017,.022,.017],cream,6,1.35);
    }
  }
}

function plant(f:Parts, x:number,y:number,z:number,size:number,color:string) {
  const h = size*.37;
  f.bar([x,y,z],[x,y+h,z],.18*size,color,15,.25*size);
  f.bar([x,y+h*.81,z],[x,y+h,z],.269*size,color,15);
  f.bar([x,y+h,z],[x,y+h+.003,z],.215*size,shadow,15);
  for(let i=0;i<13;i++){
    const a = i*2.4, r = size*(.51-i*.025), peak = size*(.42+i*.027);
    const point = (scale:number, h:number, w:number): Point => [
      x+Math.cos(a)*scale*r+Math.sin(a)*w*size,y+h*peak+.35*size,
      z+Math.sin(a)*scale*r-Math.cos(a)*w*size
    ];
    const base = point(0,0,0), tip = point(1,.8,0), vein=point(.57,.75,0);
    for(const s of [-1,1]){
      const c = s<0 ? '#38815c' : '#66b668';
      const leaf = point(.55,.68,.142*s);
      f.face(c,[base,leaf,vein]); f.face(c,[vein,leaf,tip]);
    }
  }
}

function books(f: Parts, x: number,y:number,z:number,count:number,offset=0) {
  for(let i=0;i<count;i++){
    const h=.189+.11*Math.abs(Math.sin(4.657*i+offset));
    const d=.174+.047*Math.abs(Math.sin(2.62*i));
    const w=.032+.036*Math.abs(Math.sin(i*6.47+offset));
    const c=toys[(i*3+offset)%8];
    f.box([x+w/2,y+h/2,z+d/2],[w,h,d],c);
    for(const dy of [.024,h-.034]) f.box([x+w/2,y+dy,z],[w-.007,.011,.003],cream,.81);
    if(i%3===0)f.box([x+w/2,y+.093,z],[w*.4,.068,.004],brass);
    x+=w+.002;
  }
}

function basket(f:Parts,x:number,y:number,z:number,w:number,h:number,c:string) {
  f.box([x,y+h/2,z+.16],[w,h,.32],c);
  f.box([x,y+h-.017,z+.16],[w+.015,.036,.348],c,1.21);
  f.box([x,y+h-.05,z-.002],[w,.012,.005],c,.53);
  f.box([x,y+h*.68,z-.003],[w*.31,.034,.011],navy);
  for(const s of [-1,1])f.bar([x+w*.155*s,y+h*.68,z],[x+w*.155*s,y+h*.68,z-.009],.017,navy,10);
  f.box([x,y+h*.34,z-.004],[w*.47,h*.235,.01],cream);
  f.box([x,y+h*.34,z-.01],[w*.33,.01,.003],edge);
}

function readingCorner(f: Parts) {
  f.box([-2.98,.252,2.48],[2.77,.426,.637],edge);
  f.box([-2.98,.252,2.154],[2.66,.348,.017],shadow);
  for(let i=0;i<5;i++)basket(f,-4.03+i*.525,.082,2.111,.467,.315,toys[(i*3+1)%8]);
  f.box([-2.98,.46,2.48],[2.81,.065,.763],birch);
  for(let i=0;i<3;i++)f.box([-3.864+.883*i,.54,2.47],[.865,.11,.692],mint);
  for(const [x,c] of [[-4.07,coral],[-3.7,brass],[-2.12,teal]] as const) {
    f.oval([x,.687,2.649],[.248,.23,.116],c,14);
    f.oval([x,.687,2.535],[.034,.034,.012],cream,8);
  }
  plant(f,-3.9,.791,2.903,.47,teal);
  plant(f,-1.52,.791,2.903,.29,coral);
  // Small wooden wheeled pull toy left on the seat.
  f.oval([-2.81,.685,2.293],[.151,.087,.081],brass);
  f.oval([-2.709,.784,2.293],[.079,.078,.067],brass);
  f.oval([-2.622,.761,2.293],[.055,.024,.044],coral);
  f.oval([-2.686,.795,2.23],[.013,.013,.012],navy,7);
  for(const x of [-2.902,-2.718]) {
    f.bar([x,.64,2.25],[x,.64,2.198],.045,coral,16);
    f.bar([x,.64,2.198],[x,.64,2.19],.017,birch,8);
  }

  f.box([2.953,.463,2.891],[3.07,.778,.08],shadow);
  for(const y of [.085,.454,.821])f.box([2.953,y,2.648],[3.11,.055,.536],birch);
  for(const x of [1.44,2.445,3.45,4.455])f.box([x,.41,2.65],[.054,.82,.484],birch);
  books(f,1.47,.482,2.413,12);
  basket(f,2.913,.481,2.442,.79,.284,coral);
  books(f,3.534,.482,2.402,14,2);
  for(const x of [1.724,2.171,3.73,4.18])basket(f,x,.112,2.433,.398,.259,x>3?mint:brass);
  books(f,2.494,.113,2.397,14,7);
  plant(f,4.12,.85,2.64,.733,'#eb8150');
  // A set of painted nesting rings and a folded storybook.
  f.bar([1.745,.848,2.607],[1.745,1.225,2.607],.023,birch);
  for(let i=0;i<6;i++)f.bar([1.745,.849+i*.058,2.607],[1.745,.9+i*.058,2.607],.151-i*.016,toys[(i*3+4)%8],22);
  f.oval([1.745,1.213,2.607],[.057,.057,.057],coral);
  for(let i=0;i<3;i++){
    const x=3.41+Math.sin(i*2)*.07,y=.869+.046*i;
    f.box([x,y,2.587],[.41,.043,.28],toys[7-i]);
    f.box([x,y,2.447],[.388,.03,.01],cream);
  }
}

function activityTable(f:Parts, side:number) {
  const x = side*3.08, z=.23, color=side<0?mint:brass;
  for(const a of [-1,1])for(const b of [-1,1]){
    f.bar([x+.396*a,0,z+.396*b],[x+.302*a,.558,z+.302*b],.035,edge,10,.044);
    f.bar([x+.396*a,0,z+.396*b],[x+.39*a,.048,z+.39*b],.039,teal,10);
  }
  f.bar([x,.528,z],[x,.607,z],.698,birch,36);
  f.bar([x,.535,z],[x,.562,z],.7,edge,36);
  f.bar([x,.606,z],[x,.613,z],.669,cream,36);
  for(const s of [-1,1]) {
    const cx = x + (s<0?-.82:.78), cz=.27, c = s<0?color:coral;
    for(const a of [-1,1])for(const b of [-1,1])
      f.bar([cx+.17*a,.008,cz+.17*b],[cx+.14*a,.295,cz+.14*b],.019,edge,8,.024);
    f.box([cx,.301,cz],[.385,.045,.396],c);
    for(const t of [-.157,.157])f.bar([cx+.167*s,.301,cz+t],[cx+.228*s,.729,cz+t],.021,birch);
    f.box([cx+.224*s,.659,cz],[.051,.173,.414],c);
    f.box([cx+.224*s,.743,cz],[.051,.014,.398],c,1.12);
  }
  // Crayons, their pencil cup and a nearly finished paper collage.
  f.box([x-.146,.619,z-.258],[.52,.01,.323],side<0?'#b4e4dc':'#b1dcff');
  f.bar([x-.24,.624,z-.268],[x-.24,.628,z-.268],.089,coral,16);
  f.bar([x-.116,.624,z-.268],[x-.116,.631,z-.268],.085,brass,3);
  f.bar([x+.191,.612,z+.07],[x+.191,.784,z+.07],.066,teal,16,.083);
  for(let i=0;i<9;i++){
    const a=i*2.4, dx=.096*Math.cos(a), dz=.096*Math.sin(a), y=.87+.033*Math.sin(i*1.21);
    const tip:Point=[x+.191+dx,y,z+.07+dz];
    f.bar([x+.191,.622,z+.07],tip,.011,toys[i%8]);
    f.bar(tip,[tip[0]+dx*.11,y+.026,tip[2]+dz*.11],.011,birch,6,.001);
  }
  for(let i=0;i<3;i++)f.bar([x+.175,.629,z-.232-.061*i],[x+.327,.629,z-.14-.086*i],.014,toys[i+1]);
}

const outlines = [28,4,3,10];
const colors = ['#f78c63','#69cfec','#f5c553','#c796eb'];

function bin(f:Parts, pieces:Parts, glints:Parts) {
  f.box([0,.058,.4],[1.034,.114,.642],shadow);
  f.box([0,.118,.4],[1.118,.068,.696],edge);
  f.box([0,.279,.4],[1.056,.3,.611],navy);
  for(const side of [-1,1]){
    f.box([0,.297,.4+side*.322],[1.09,.298,.038],birch);
    f.box([side*.539,.297,.4],[.045,.30,.688],birch);
    f.box([0,.491,.4+side*.33],[1.14,.077,.07],teal);
    f.box([side*.547,.491,.4],[.077,.077,.721],teal);
    f.box([0,.454,.4+side*.327],[1.087,.019,.058],shine,1.65);
    for(const z of [.062,.738]) {
      f.box([side*.508,.287,z],[.068,.329,.05],teal);
      for(const y of [.192,.392])f.oval([side*.508,y,z-.024],[.013,.013,.007],brass,7);
    }
    for(const x of [-.343,.343])f.box([x,.301,.056],[.164,.021,.012],edge);
  }
  f.shape([0,.29,.052],.159,28,edge,.025);
  f.shape([0,.29,.038],.139,28,navy,.025);
  f.shape([0,.29,.023],.11,10,brass,.016,-.1,1.39);
  f.box([0,.433,.4],[1.023,.018,.564],shine,1.65);
  for(let i=0;i<6;i++){
    const x=-.421+i*.166;
    f.box([x,.485,.599],[.149,.11+(i%2)*.135,.149],toys[(i*3+4)%8]);
    if(i%3===0)f.bar([x,.529,.599],[x,.634,.599],.06,birch,14);
  }
  for(let i=0;i<4;i++){
    const x = -.375 + i*.25, y = [.64,.694,.655,.713][i], z = [.258,.331,.246,.367][i];
    const r = [.109,.137,.137,.135][i], a = [-.04,.079,-.18,-.26][i];
    pieces.shape([x,y,z],r,outlines[i],colors[i],.14,a,1.08);
    pieces.shape([x,y,z-.073],r*.79,outlines[i],cream,.009,a,1.38);
    pieces.shape([x,y,z-.079],r*.63,outlines[i],colors[i],.008,a,1.08);
  }
  for(let i=0;i<14;i++){
    const x=.558*Math.sin(i*2.41), y=.628+(i%7)*.076, z=.24+.32*Math.cos(i*2.41);
    glints.shape([x,y,z],.012+(i%3)*.006,4,i%2?shine:cream,.005,.785,1.52);
    if(i%3===0)glints.box([x,y,z],[.005,.077,.006],cream,1.53);
  }
}

/** A toy cabinet with one working hinge. The central inlay has the four
 * recovered blocks and an empty socket, foreshadowing the playground. */
function cabinet(f:Parts, door:Parts, goo:Parts, frame:Parts) {
  f.box([0,.806,2.909],[2.45,1.582,.062],shadow);
  f.box([0,.055,2.616],[2.327,.11,.451],shadow);
  for(const x of [-1.195,-.51,.51,1.195])f.box([x,.808,2.613],[.062,1.529,.536],birch);
  for(const y of [.118,.629,1.574])f.box([0,y,2.613],[2.477,.063,.578],birch);
  f.box([0,1.61,2.613],[2.51,.031,.589],edge);
  for(const s of [-1,1]){
    const x=.852*s;
    f.box([x,1.082,2.613],[.632,.051,.538],birch);
    basket(f,x,.151,2.401,.551,.395,s<0?mint:coral);
    basket(f,x,.662,2.414,.558,.338,s<0?brass:lilac);
    if(s<0) books(f,-1.131,1.109,2.41,9,5);
    else {
      for(let j=0;j<3;j++)f.box([x-.151+j*.151,1.187,2.53],[.148,.148,.148],toys[j]);
      f.bar([x+.081,1.264,2.53],[x+.081,1.422,2.53],.082,mint,17);
      f.shape([x-.112,1.352,2.53],.169,3,coral,.154);
    }
    basket(f,s*.228,.151,2.39,.421,.393,s<0?teal:brass);
  }
  f.box([0,1.112,2.79],[.955,.885,.106],navy);
  door.box([.465,0,0],[.93,.858,.071],teal);
  door.box([.465,0,-.037],[.851,.776,.02],mint);
  door.box([.465,0,-.048],[.792,.716,.016],teal);
  for(const y of [-.294,.294]){
    door.bar([.013,y-.06,-.052],[.013,y+.06,-.052],.021,brass);
    door.box([.061,y,-.056],[.088,.052,.014],brass);
    door.oval([.082,y,-.066],[.009,.009,.005],shadow,6);
  }
  door.shape([.458,0,-.061],.244,28,navy,.022);
  door.shape([.458,0,-.076],.199,10,brass,.03,-.171);
  door.shape([.458,0,-.093],.139,10,cream,.014,-.171,1.37);
  door.bar([.809,0,-.04],[.809,0,-.104],.027,edge);
  door.oval([.809,0,-.129],[.062,.062,.049],brass,12);
  door.oval([.793,.023,-.172],[.019,.011,.008],cream,7,1.48);
  for(let i=0;i<6;i++) {
    const dx=.069*Math.cos(i*TAU/6),dy=.068*Math.sin(i*TAU/6);
    goo.oval([dx,dy,0],[.057,.078,.051],'#ff71ac',10);
    goo.oval([dx-.008,dy+.023,-.045],[.016,.015,.009],'#ffebef',6);
    if(i%2===0)goo.oval([dx,.013-.063*i,-.012],[.015,.055,.016],'#ff71ac',9);
  }
  frame.shape([0,0,0],.398,32,brass,.079);
  frame.shape([0,0,-.044],.366,32,navy,.039);
  frame.shape([0,0,-.068],.139,4,shine,.024,Math.PI/4,1.5);
  frame.shape([0,0,-.081],.103,4,navy,.024,Math.PI/4);
  for(let i=0;i<4;i++){
    const x=Math.cos(i*Math.PI/2)*.23, y=Math.sin(i*Math.PI/2)*.23;
    frame.shape([x,y,-.069],.114,outlines[i],colors[i],.052,0,1.27);
  }
}

export function createClassroom(scene: Scene) {
  const material = classroomLight(scene);
  const root = new TransformNode('preschool',scene);
  const room = new Parts(), door = new Parts(), goo = new Parts(), frame = new Parts();
  const shapes = new Parts(), sparkles = new Parts();
  architecture(room);
  courtyard(room);
  readingCorner(room);
  activityTable(room,-1);
  activityTable(room,1);
  cabinet(room,door,goo,frame);
  bin(room,shapes,sparkles);
  room.build(scene,material,'classroom',root);
  const hinge = door.build(scene,material,'hinge',root);
  hinge.position.set(-.465,1.101,2.352);
  const blob = goo.build(scene,material,'goo',hinge);
  blob.position.set(.809,0,-.145);
  // The airborne bead and trailing drops fly from Luna's glove to the
  // latch. Only the splat remains parented to the moving door.
  const spray = new Parts();
  for (let i=0; i<4; i++) {
    const d = i*.094, r=.065-.014*i;
    spray.oval([-d,-.57*d,-d],[r,r,r],'#ff71ac',10);
    spray.oval([-d-.27*r,-.57*d+.45*r,-d-.82*r],[.28*r,.2*r,.24*r],'#fff3fa',7,1.35);
  }
  const bead = spray.build(scene,material,'bead',root);
  const socket = frame.build(scene,material,'frame',root);
  const blocks = shapes.build(scene,material,'blocks',root);
  const shimmer = sparkles.build(scene,material,'shimmer',root);

  function update(stage:string,time:number,_dt:number,still:boolean,placed:number) {
    const t = still ? 0 : time;
    const opening = stage === 'ramp';
    const jam = stage === 'cubby';
    const swing = opening ? Math.min(1,Math.max(0, (time-.305)/.39)) : 0;
    const spring = 1-Math.pow(1-swing,3)*Math.cos(swing*4.03);
    const strain = jam && !still ? Math.max(0,Math.cos(t*3.42))**3 : 0;
    hinge.rotation.y = (still && opening ? 1 : spring)*1.747 + strain*(.024+.028*Math.sin(t*42));
    hinge.rotation.z = strain*.019*Math.sin(t*51);
    const shot = Math.min(1,Math.max(0,(time-.067)/.221));
    bead.setEnabled(opening && !still && shot>0 && shot<1);
    if (bead.isEnabled()) {
      bead.position.set(-.62+.964*shot,.507+.594*shot+.26*Math.sin(Math.PI*shot),.934+1.273*shot);
      bead.scaling.setAll(Math.min(1,shot*6));
    }
    blob.setEnabled(opening && (still || time>.269));
    blob.scaling.setAll(still?1:Math.max(.003,Math.min(1,(time-.269)*18))*(1+.052*Math.sin(time*24)));
    const click = still ? 1 : Math.min(1,Math.max(0,(time-.46)/.304));
    socket.position.set(0,1.101,opening?2.36+.263*click:2.623);
    const hovering = placed<4 && !jam && !opening;
    blocks.setEnabled(hovering);
    shimmer.setEnabled(hovering);
    blocks.position.y = Math.sin(t*2.03)*.034 + (stage==='sort'?.074:0);
    shimmer.position.y = .081*Math.sin(t*2.9);
    shimmer.position.x = .036*Math.sin(t*3.7);
    material.setFloat('glow',hovering ? 1.16+.154*Math.cos(t*2.72) : .147);
  }
  update('arrive',0,0,true,0);
  return {root,update};
}
