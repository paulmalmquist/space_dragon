import type { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import type { Material } from '@babylonjs/core/Materials/material.js';
import { NEIGHBORHOOD } from './neighborhood.ts';
import { Joinery, type P } from './departure-house-batch.ts';

const ivory='#f3efdf',light='#fffbf1',linen='#cec7b9',deep='#443d38',iron='#2e3738';

/** Panel relief is actual depth where the player passes close to the garage.
 * The existing door is the continuous backing and weather seal. */
function garageFront(batch:Joinery){
  const garage=NEIGHBORHOOD.home.garage,x=garage.x-garage.depth/2,z=garage.z;
  const panel=(u:number,y:number,out:number,w:number,h:number,d:number,color:string)=>
    batch.box(x-out,y,z-u,d,h,w,color);
  for(let row=0;row<4;row++){
    const y=.451+row*.668;
    if(row)panel(0,y-.334,.149,5.501,.012,.015,'#827c72');
    for(let i=-2;i<=2;i++){
      const u=i*1.069;
      panel(u,y,.155,.974,.504,.029,linen);
      panel(u,y,.171,.929,.458,.024,light);
      if(row===3){
        panel(u,y,.186,.865,.393,.018,'#324044');
        panel(u,y-.02,.196,.807,.303,.013,'#506369');
        for(const d of [-1,1])panel(u+d*.141,y,.218,.028,.396,.027,ivory);
        panel(u,y,.219,.875,.025,.027,ivory);
      }else{
        panel(u,y,.186,.867,.394,.019,'#bfb9ab');
        panel(u,y-.008,.205,.792,.331,.038,'#ece9df');
        panel(u,y+.161,.224,.787,.014,.008,light);
      }
    }
  }
  panel(0,.11,.154,5.533,.065,.052,iron);
  panel(0,2.91,.217,5.931,.204,.268,ivory);
  panel(0,3.009,.244,6.055,.042,.372,light);
  for(const dir of [-1,1]){
    const u=dir*3.135;
    panel(dir*2.763,1.465,.176,.043,2.74,.068,deep);
    panel(dir*2.88,1.453,.236,.178,2.815,.18,ivory);
    panel(dir*2.911,1.456,.336,.043,2.727,.039,light);
    panel(u,2.102,.151,.172,.492,.198,iron);
    panel(u,2.086,.309,.179,.333,.18,'#edcb91');
    for(const end of [-1,1]){
      panel(u,2.09+end*.18,.302,.211,.055,.226,iron);
      panel(u+end*.084,2.086,.388,.016,.332,.023,iron);
    }
    panel(u,2.09,.405,.19,.018,.015,iron);
  }
  panel(-3.116,1.465,.097,.135,.236,.073,iron);
  panel(-3.116,1.515,.143,.104,.077,.026,linen);
  for(let i=0;i<4;i++)for(const col of [-1,0,1])panel(-3.116+col*.031,1.46-i*.026,.141,.023,.019,.018,light);
  // Linear drain and a grated outlet at the low side of the garage slab.
  panel(0,.08,.459,4.68,.012,.143,iron);
  for(let i=-37;i<=37;i++)panel(i*.062,.087,.459,.039,.008,.132,'#877f74');
}

// A curved mulch edge, pool of shade at the roots, and a lighter crown.
// The centres of the larger beds match the instanced live foliage.
function bed(b:Joinery,x:number,z:number,rx:number,rz:number,height=.041) {
  const p=(t:number,r:number,h:number):P=>[x+rx*r*Math.cos(t),h,z+rz*r*Math.sin(t)];
  for(let i=0;i<36;i++){
    const a=i*Math.PI/18,c=(i+1)*Math.PI/18;
    b.face('#38291f',[[x,height+.018,z],p(a,.96,height),p(c,.96,height)],.75+.155*Math.sin(i*7));
    b.face('#78553d',[p(a,.96,height),p(c,.96,height),p(c,1,height),p(a,1,height)]);
    b.face('#493021',[p(a,1,-.075),p(c,1,-.075),p(c,1,height),p(a,1,height)]);
  }
}

/** Clusters of pointed, folded bracts on the tips of arching green stems. */
function bougainvillea(b:Joinery,x:number,z:number,h:number,peach=false){
  const greens=['#526129','#507234','#294623','#7b9536','#3e5b23'];
  const blooms=peach?['#feaa64','#f46a35','#dc4031']:['#de324e','#eb537f','#b01b59'];
  for(let i=0;i<24;i++){
    const a=2.4*i+x,c=Math.cos(a),s=Math.sin(a);
    const radius=h*(.19+.066*(i%8));
    const reach=h*(.67+.26*Math.cos(i*.808));
    const point=(d:number,y:number,side=0):P=>[x+c*d-s*side,.053+y,z+s*d+c*side];
    const apex=point(radius,reach);
    b.face(greens[i%5],[point(0,0),point(radius*.83,reach,-h*.18),apex,point(radius*.77,reach,h*.185)]);
    for(const dir of [-1,1]){
      const leaf=point(radius*1.3,reach*.75,dir*.124*h);
      b.face(greens[(i+1)%5],[point(radius*.51,reach*.61),point(radius,reach*.94,dir*h*.16),leaf]);
      b.face(greens[(i+2)%5],[apex,leaf,point(radius*.82,reach*.59,dir*.12*h)]);
    }
    if(i%3===0||reach<.48*h)continue;
    for(let j=0;j<3;j++){
      const phi=j*2.094+a,u=Math.cos(phi),v=Math.sin(phi);
      b.face(blooms[(i+j)%3],[apex,point(radius+.062*u,.032+reach,.062*v),
        point(radius+.034*u-.043*v,.093+reach,.035*v+.043*u)]);
    }
  }
}

export function plantYard(root:TransformNode,paint:Material){
  const detail=new Joinery(),beds=new Joinery();
  garageFront(detail);
  // Frame the garage with a short return of the white side-yard fence.
  for(let i=0;i<=5;i++){
    const x=14.65-i*1.59;
    detail.box(x,.69,-31.02,.149,1.51,.149,ivory);
    detail.box(x,1.453,-31.02,.203,.063,.203,light);
    if(i===5)break;
    for(const y of [.286,1.057])detail.box(x-.795,y,-31.048,1.584,.122,.083,linen);
    for(let j=0;j<12;j++)detail.box(x-.135-j*.12,.642,-30.986,.107,1.264,.048,ivory);
  }
  bed(beds,10.415,-29.79,4.34,1.021);
  for(let i=0;i<9;i++)bougainvillea(beds,7.396+i*.792,-29.281+.11*Math.sin(3*i),.536+.305*Math.sin(i*.634)**2);
  bed(beds,7,-14.123,1.655,2.196);
  for(const [x,z,h] of [[7.8,-13.298,.62],[8.17,-14.019,.441],[7.947,-14.715,.521],[7.506,-15.52,.385],
    [6.71,-15.154,.628],[6.17,-13.27,.542]])bougainvillea(beds,x,z,h,true);
  // Continue planting at the corner where the walk turns into the drive.
  bed(beds,12.529,-20.56,.8,.91);
  bougainvillea(beds,12.442,-20.66,.842);
  bougainvillea(beds,11.98,-20.287,.41);
  for(const z of [-12.592,-15.844,-19.584]) {
    detail.shaft([8.574,-.065,z],[8.574,.36,z],.024,iron);
    detail.shaft([8.574,.326,z],[8.574,.411,z],.054,'#ebcf9c',.074);
    detail.shaft([8.574,.407,z],[8.574,.464,z],.128,iron,.037);
  }
  detail.attach(root,'garage-joinery',paint,true);
  beds.attach(root,'garden-borders',paint);
}
