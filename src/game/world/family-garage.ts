import type { Scene } from '@babylonjs/core/scene';
import type { Material } from '@babylonjs/core/Materials/material';
import type { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import type { Kit } from './kit';
import { FrontageForms } from './frontage-forms';
import type { Point } from './frontage-forms';
import { GARAGE_FLOOR as G } from '../traversal/home-block';

const ivory='#e8e5da', iron='#3a414c', chrome='#b7bdc1', rubber='#1b2028';

/** Child's bicycle in the narrow bay opposite the threshold. Rings are
 * swept directly into one static batch, including spokes and training wheels. */
function bicycle(p: FrontageForms, m: FrontageForms, x: number, z: number, pink: boolean) {
  const enamel = pink ? '#dc4284' : '#208caa', tyre = pink ? '#eee6d6' : rubber;
  const s=pink ? .87 : 1, flip=pink ? -1 : 1;
  const pt = (u:number,v:number,w=0):Point => [x+u*s*flip,G+v*s,z+w*s];
  const ring = (u:number, v:number, w:number, r:number, section:number, tone:string, segments=24) => {
    const loop = (i:number):Point[] => {
      const theta=i*Math.PI*2/segments;
      const a=Math.cos(theta), b=Math.sin(theta);
      return Array.from({length:6},(_,k) => {
        const phi=-k*Math.PI/3*flip, d=r+section*Math.cos(phi);
        return pt(u+a*d,v+b*d,w+section*Math.sin(phi));
      });
    };
    let start=loop(0);
    for(let i=1;i<=segments;i++) {
      const end=loop(i);
      p.extrusion(start,end,tone,false);
      start=end;
    }
  };
  for (const u of [-.405,.405]) {
    ring(u,.244,0,.216,.028,tyre);
    ring(u,.244,0,.184,.012,pink ? '#ee7dbc' : chrome);
    m.bar(pt(u,.244,-.07),pt(u,.244,.07),.026,iron);
    for (let i=0;i<8;i++) {
      const t=i*Math.PI/8;
      const a=.179*Math.cos(t), b=.179*Math.sin(t);
      m.bar(pt(u-a,.244-b),pt(u+a,.244+b),.0026,chrome,4);
    }
    for (const sign of [-1,1]) {
      p.bar(pt(u,.244,sign*.042),pt(u<0 ? -.137:.314,u<0?.531:.609,sign*.022),.015,enamel);
    }
  }
  for (const sign of [-1,1]) {
    p.bar(pt(-.405,.244,sign*.043),pt(-.044,.251,sign*.023),.016,enamel);
    if (pink) {
      m.bar(pt(-.405,.244,sign*.051),pt(-.417,.071,sign*.207),.011,chrome,5);
      ring(-.417,.071,sign*.207,.054,.016,tyre,14);
      m.bar(pt(-.417,.071,sign*.183),pt(-.417,.071,sign*.23),.043,enamel,12);
    }
  }
  p.bar(pt(-.044,.251),pt(-.137,.537),.024,enamel);
  p.bar(pt(-.044,.251),pt(.325,.556),.023,enamel);
  p.bar(pt(-.11,.451),pt(.314,.605),.015,enamel);
  p.bar(pt(-.044,.251,-.053),pt(-.044,.251,.051),.075,enamel,14);
  m.bar(pt(-.044,.251,-.06),pt(.026,.197,-.06),.008,chrome);
  p.box(pt(.026,.197,-.098),[.062,.021,.075],iron);
  p.bar(pt(-.405,.25,-.042),pt(-.042,.296,-.042),.021,ivory);
  m.bar(pt(-.137,.536),pt(-.17,.674),.015,chrome);
  p.box(pt(-.15,.672),[.184,.045,.091],pink ? ivory : rubber);
  p.bar(pt(.308,.578),pt(.284,.685),.019,enamel);
  m.bar(pt(.284,.678),pt(.296,.818),.013,chrome);
  m.bar(pt(.296,.818,-.199),pt(.296,.818,.199),.012,chrome);
  for (const sign of [-1,1]) {
    m.bar(pt(.296,.818,.19*sign),pt(.239,.864,.205*sign),.011,chrome);
    p.bar(pt(.245,.86,.205*sign),pt(.137,.856,.22*sign),.019,pink ? enamel : rubber);
  }
  if (pink) {
    // The little pink helmet hangs off the seat by its chin strap.
    for (const offset of [-.076,.076]) {
      p.bar(pt(-.157,.685,-.012),pt(-.154+offset,.546,-.151),.007,rubber,5);
    }
    const brim = (r:number, h:number):Point[] => Array.from({length:12},(_,i) => {
      const angle=i*Math.PI/6;
      return pt(-.154+.141*r*Math.cos(angle),h,-.151+.112*r*Math.sin(angle));
    });
    p.extrusion(brim(1,.407),brim(1,.428),rubber);
    p.extrusion(brim(1.01,.429),brim(.923,.505),'#ea78aa');
    p.extrusion(brim(.923,.505),brim(.482,.561),'#f996c0');
    for (const dx of [-.046,.02])
      p.bar(pt(-.154+dx,.469,-.251),pt(-.123+dx,.492,-.246),.009,'#62304c',6);
    // A slatted, pale shopping basket clipped to the handlebars.
    p.box(pt(.424,.634),[.15,.01,.189],ivory);
    for (let i=0;i<5;i++) {
      const d=.019+i*.031;
      p.box(pt(.424,.633+d),[.161+d*.142,.012,.178+d*.272],i===4 ? ivory : '#f398b9');
    }
    for (const side of [-1,1]) for (const dx of [-.088,-.025,.033,.086])
      p.bar(pt(.424+dx,.633,.1*side),pt(.424+dx,.784,.127*side),.005,ivory,5);
  }
}

/** Raised four-section garage door. The video shows a closed door, but
 * opening it onto the driveway keeps this route playable in both directions. */
function liftDoor(p: FrontageForms, m: FrontageForms) {
  for (const z of [3.702,7.948]) {
    m.box([-17.203,1.148,z],[.042,2.216,.048],chrome);
    const turn = (i:number):Point => {
      const t=i*Math.PI/12;
      return [-16.957-.246*Math.cos(t),2.253+.246*Math.sin(t),z];
    };
    for(let i=0;i<6;i++) m.bar(turn(i),turn(i+1),.028,chrome,6);
    m.box([-15.741,2.499,z],[2.444,.048,.052],chrome);
    for(const x of [-16.473,-15.024,-14.563]) {
      m.box([x,2.567,z],[.049,.185,.041],iron);
      m.box([x,2.639,z],[.158,.023,.067],chrome);
    }
  }
  for (let row=0;row<4;row++) {
    const x=-16.797+row*.599;
    p.box([x,2.517,5.825],[.594,.046,4.131],ivory);
    for (const x0 of [-.261,.261]) m.box([x+x0,2.478,5.825],[.037,.038,4.122],chrome);
    for (const z of [3.827,4.811,5.832,6.846,7.809]) {
      m.box([x,2.484,z],[.593,.025,.063],chrome);
      m.box([x-.282,2.457,z],[.084,.024,.067],iron);
      m.bar([x-.292,2.454,z-.041],[x-.292,2.454,z+.041],.017,chrome);
    }
  }
  m.box([-14.515,2.518,5.825],[.956,.043,.054],iron);
  p.box([-13.995,2.472,5.825],[.369,.198,.365],iron);
  p.box([-13.995,2.399,5.825],[.378,.062,.368],ivory);
  m.bar([-14.362,2.499,5.825],[-14.362,2.146,5.825],.004,'#8b5742',5);
  p.box([-14.362,2.136,5.825],[.084,.033,.039],'#c3372b');
}

/** Cream storage cabinets, wire shelves, water packs, ladder, boxes
 * and a blue recycling bin follow the silhouettes at 00:58–01:04. */
function supplies(p: FrontageForms, m: FrontageForms) {
  for (const z of [4.21,8.056]) {
    p.box([-10.852,G+1.001,z],[.61,2.002,1.418],'#b5afa2');
    p.box([-11.161,1.077,z],[.018,1.921,1.391],iron);
    for(const dir of [-1,1]) {
      for(const [y,h] of [[.543,.837],[1.503,1.065]]) {
        p.box([-11.188,y,z+dir*.352],[.048,h,.694],ivory);
        m.bar([-11.22,y-h*.22,z+dir*.047],[-11.22,y-.03,z+dir*.047],.009,iron);
      }
    }
    for (const dx of [-.47,-.271,.29]) {
      m.bar([-10.944,2.041,z+dx],[-10.944,2.187,z+dx],.082,chrome,14);
      p.bar([-10.944,2.064,z+dx],[-10.944,2.16,z+dx],.083,dx<0 ? '#295c77' : '#98442c',14);
    }
  }
  const bins = ['#305b80','#686868','#cba06c','#819793','#365067','#cac6b8'];
  for (const x of [-11.198,-10.595]) for (const z of [5.054,6.16,7.219])
    m.box([x,G+1.062,z],[.031,2.124,.031],iron);
  for (let level=0;level<5;level++) {
    const y=G+.103+level*.446;
    m.box([-10.904,y,6.137],[.643,.039,2.21],iron);
    m.box([-11.226,y,6.137],[.009,.014,2.21],chrome);
    for(let j=0;j<4;j++) {
      const z=5.33+.531*j;
      const h=.201+.15*Math.abs(Math.sin(9*j+level*7));
      if (level===2 && j<2) {
        for (let i=0;i<3;i++) for (const offset of [-.096,.096]) {
          const x=-11.114+i*.165;
          p.bar([x,y+.021,z+offset],[x,y+.216,z+offset],.068,'#829dab',12);
          p.bar([x,y+.216,z+offset],[x,y+.254,z+offset],.068,'#829dab',12,.028);
          p.bar([x,y+.254,z+offset],[x,y+.276,z+offset],.03,'#256b96',10);
          p.bar([x,y+.083,z+offset],[x,y+.155,z+offset],.069,'#346d93',12);
        }
      } else {
        const cardboard=(j+level)%3===0, color=cardboard ? '#bc8861' : bins[(j*7+level*2)%bins.length];
        p.box([-10.911,y+.02+h/2,z],[.498,h,.447],color);
        p.box([-10.911,y+.016+h,z],[.519,.02,.466],cardboard ? '#c79d73': '#465269');
        p.box([-11.165,y+.02+h*.58,z],[.009,.051,.139],cardboard ? '#ecdfcb' : '#202635');
        if (cardboard) p.box([-11.158,y+.02+h/2,z],[.012,h,.047],'#d5b28d');
      }
    }
  }
  // Folded ladder and spare cartons in the strip behind the bicycles.
  for (const x of [-12.321,-11.836])
    m.bar([x,G,8.356],[x,2.128,8.782],.034,chrome,6);
  for(let i=1;i<8;i++) {
    const y=G+i*.266;
    m.box([-12.078,y,8.356+i*.054],[.482,.035,.074],chrome);
  }
  for (const [x,y,z,w,h] of [[-11.661,.28,8.395,.48,.481],[-11.635,.744,8.42,.408,.428],[-12.504,.236,8.556,.341,.395]]) {
    p.box([x,y,z],[w,h,.418],'#be8c68');
    p.box([x,y,z-.212],[.065,h,.009],'#d3b392');
  }
  const blue = '#164d9b';
  p.bar([-11.973,G,8.237],[-11.973,.752,8.237],.18,blue,16,.232);
  p.bar([-11.973,.723,8.237],[-11.973,.773,8.237],.241,'#2355ad',16);
  p.bar([-11.973,.773,8.237],[-11.973,.775,8.237],.222,'#1b2b45',16);
}

export function addFamilyGarage(scene: Scene, floor: Kit, overhead: Kit,
    paint: PBRMaterial, alloy: PBRMaterial, lamp: Material) {
  const p=new FrontageForms(), m=new FrontageForms();
  const walls=new FrontageForms(), tracks=new FrontageForms();
  // Interior drywall over the collision shell. Leave two separate openings.
  function line(x:number,z:number,w:number,d:number) {
    walls.box([x,1.343,z],[w,2.62,d],'#d9d6cf');
    walls.box([x,.126,z],[w+.016,.18,d+.016],'#948e86');
    walls.box([x,2.605,z],[w+.035,.088,d+.035],ivory);
  }
  line(-13.9,8.889,6.82,.026);
  line(-10.511,6,.026,5.8);
  line(-17.289,3.425,.026,.65);
  line(-17.289,8.4,.026,1);
  line(-16.75,3.111,1.1,.026);
  line(-12.50,3.111,4,.026);
  walls.box([-15.35,2.531,3.111],[1.71,.223,.031],ivory);
  walls.box([-17.289,2.532,5.825],[.029,.224,4.16],ivory);
  walls.box([-13.898,2.673,6],[6.817,.052,5.806],ivory);
  // Rack above the bikes, with small tool cases and folded camping gear.
  for (const x of [-14.644,-13.674,-12.73]) {
    tracks.box([x,1.442,8.85],[.027,.492,.023],iron);
    tracks.box([x,1.657,8.666],[.031,.029,.392],iron);
    tracks.bar([x,1.289,8.832],[x,1.646,8.514],.012,iron,5);
  }
  walls.box([-13.687,1.697,8.666],[2.211,.046,.393],'#998365');
  for (const [x,w,h,col] of [[-14.524,.371,.274,'#50665a'],[-14.145,.34,.202,'#545862'],[-12.879,.413,.24,'#bc9a5e']] as const) {
    walls.box([x,1.72+h/2,8.687],[w,h,.318],col);
    walls.box([x,1.713+h,8.687],[w+.019,.036,.337],iron);
    walls.box([x,1.682+h/2,8.526],[.096,.033,.009],'#dbcead');
  }
  for (const y of [1.793,1.925]) {
    const mid = -13.533+(y-1.793)*.236;
    walls.bar([mid-.342,y,8.661],[mid+.342,y,8.661],.085,'#2f4848',9);
    for (const dx of [-.186,.186])
      walls.bar([mid+dx-.015,y,8.661],[mid+dx+.015,y,8.661],.09,'#bda470',9);
  }
  liftDoor(walls,tracks);
  for (const z of [4.39,7.25]) {
    tracks.box([-12.29,2.554,z],[1.32,.049,.229],chrome);
    for (const x of [-12.828,-11.756]) tracks.box([x,2.604,z],[.041,.097,.128],iron);
    for(const side of [-1,1])
      overhead.box([1.222,.031,.053],[-12.29,2.514,z+side*.055],lamp,'world',2,false);
  }
  // Narrow joints across the poured slab and a black rubber sill.
  for(const x of [-15.142,-12.945])
    p.box([x,G+.0008,6],[.009,.001,5.78],'#645f55');
  for(const z of [5.201,7.256])
    p.box([-13.888,G+.0008,z],[6.748,.001,.009],'#68625b');
  p.box([-17.35,G+.003,5.825],[.081,.007,4.149],rubber);
  supplies(p,m);
  bicycle(p,m,-13.183,8.273,true);
  bicycle(p,m,-14.181,8.589,false);
  walls.submit(scene,overhead,paint,'world');
  tracks.submit(scene,overhead,alloy,'world');
  p.submit(scene,floor,paint,'world');
  m.submit(scene,floor,alloy,'world');
}
