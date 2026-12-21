import type { Scene } from '@babylonjs/core/scene.js';
import type { Material } from '@babylonjs/core/Materials/material.js';
import { figure, type Point } from './street-life-geometry.ts';
import { dogWalk, flocks, ibisPose } from './street-life-motion.ts';

const sides = [-1, 1];
const feather = '#e8e7de', primaries = '#2a303a', coral = '#b74d35';

function whiteIbis(scene: Scene, white: Material, index: number) {
  const { oval, cylinder, joint, finish } = figure();
  oval(feather, [0,.31,-.02], .186,.19,.345, .13);
  oval('#d3d4cf', [0,.34,-.19], .124,.057,.186, .08);
  const neck = joint(() => {
    oval(feather, [0,.078,.016], .121,.235,.13,.28);
    oval(feather, [0,.195,.064], .076,.213,.081,.42);
  });
  const head = joint(() => {
    oval(feather, [0,0,0], .091,.087,.125);
    oval(coral, [0,-.002,.043], .086,.063,.066);
    for (const side of sides) oval('#161925',[.042 * side,.007,.031],.012,.015,.016);
    // The red, downcurved bill and black-tipped primaries identify this
    // coastal wader both on the lawn and in silhouette overhead.
    oval('#cd6041',[0,-.012,.094],.031,.026,.121,.19);
    oval(coral,[0,-.038,.162],.019,.019,.085,.47);
    oval('#7a3e37',[0,-.063,.199],.014,.014,.038,.89);
  });
  const legs = sides.map(side => joint(() => {
    cylinder(coral,[side*.038,-.12,0],.012,.017,.237,0,6);
    oval('#c05a43',[side*.038,-.128,0],.023,.025,.021);
    for (const dir of [-1,0,1]) oval(coral,[side*.038+dir*.013,-.24,.016],.009,.01,.068,0,0,dir*.4);
  }));
  const wings = sides.map(side => joint(() => {
    oval('#dfdfd7',[side*.101,0,-.024],.297,.066,.243,0,0,side*.2);
    oval(feather,[side*.27,0,-.046],.292,.041,.195,0,0,side*.03);
    for (let i=0;i<7;i++) {
      const tip = i<4;
      oval(tip?primaries:'#cfcec7', [side*(.421-.012*i*i/2),.001,-.003-.019*i],
        .176-.01*i,.018,.038,0,0,side*(.1+i*.135));
    }
  }));
  const {mesh,refresh} = finish(scene,'ibis.'+index,white);
  function pose(p: ReturnType<typeof ibisPose>, reduced: boolean) {
    mesh.position.set(p.x,p.y,p.z);
    mesh.rotation.y = p.yaw;
    const angle = 2.01*p.dip + 1.06*p.extend;
    neck(0,.31,.12,angle);
    const c = Math.cos(angle), s = Math.sin(angle);
    head(0,.31+.26*c-.1*s,.12+.26*s+.1*c,.14*p.dip-.23*p.extend);
    for (let i=0;i<2;i++) {
      const side = sides[i];
      legs[i](0,.245,.017*side,1.37*p.extend);
      const open = p.unfold;
      // Fold the outer primaries back against the tail while foraging.
      wings[i](side*.069,.345,.059,0,side*open*(reduced?.24:p.flap),side*1.5*(1-open),1,.61+.39*open);
    }
    refresh();
  }
  return {mesh,pose};
}

function terrier(scene: Scene, white: Material) {
  const { oval, joint, link, finish } = figure();
  const chestnut = '#b07442', cream = '#f1e0b8', dark = '#382c28', strap = '#a7392c';
  const body = joint(() => {
    oval(chestnut,[0,.309,0],.204,.218,.50);
    oval(cream,[0,.323,.163],.194,.243,.209,.22);
    oval('#816041',[0,.376,-.069],.176,.106,.336);
    oval(strap,[0,.312,.076],.214,.229,.046);
    oval(strap,[0,.414,.128],.042,.046,.155,.035);
  });
  const head = joint(() => {
    oval(chestnut,[0,0,0],.182,.189,.183);
    oval(cream,[0,-.028,.084],.105,.091,.14);
    oval(dark,[0,-.008,.144],.057,.045,.036);
    for(const side of sides) {
      oval(dark,[side*.052,.012,.072],.024,.025,.022);
      oval('#704735',[side*.091,-.002,-.02],.038,.161,.09,.3,side*.1);
      oval('#e6b17b',[side*.048,.043,.066],.032,.018,.02);
    }
  });
  const tail = joint(() => {
    oval(chestnut,[0,.069,-.06],.043,.233,.053,-.68);
    oval(cream,[0,.166,-.128],.037,.078,.046,-.4);
  });
  const legs = [-1,1].flatMap(end => sides.map(side => ({
    side, end, upper:link(chestnut,.093,.058), lower:link(cream,.054,.041),
    paw:joint(()=>oval(cream,[0,.024,.017],.058,.052,.083)),
  })));
  const leash = Array.from({length:6},()=>link('#5c3932',.013));
  const {mesh,refresh} = finish(scene,'terrier',white);
  function pose({dog,gait,waist}: ReturnType<typeof dogWalk>, reduced: boolean) {
    mesh.position.set(dog.x,.12,dog.z);
    mesh.rotation.y=dog.yaw;
    const bob = reduced ? 0 : .009*Math.cos(gait*4*Math.PI);
    body(0,bob,0);
    head(0,.452+1.4*bob,.232,.16-3*bob,0,reduced?0:.16*Math.sin(dog.elapsedSeconds*1.33));
    tail(0,.321+bob,-.209,0,reduced?0:.57*Math.sin(dog.elapsedSeconds*8));
    for (const {side,end,upper,lower,paw} of legs) {
      // Opposite diagonal pairs support the animal. A planted paw travels
      // backward in model space at the same speed as the body advances.
      const phase = (gait + (side===end ? 0 : .5)) % 1;
      const swing = Math.max(0,phase*2-1);
      const stride = phase<.5 ? .1875-.75*phase : -.1875*Math.cos(Math.PI*swing);
      const x = side*.064, z = end*.148, lift = .065*Math.sin(Math.PI*swing);
      const knee: Point = [x,.151+lift*.55,z+stride*.49-.032*end];
      upper([x,.301+bob,z],knee);
      lower(knee,[x,.029+lift,z+stride]);
      paw(x,lift,z+stride);
    }
    let prev: Point = [0,.43+bob,.102];
    for (let i=0;i<leash.length;i++) {
      const t = (i+1)/leash.length;
      const next: Point = [waist[0]*t, (.43+bob)*(1-t)+waist[1]*t-.158*Math.sin(Math.PI*t), .102*(1-t)+waist[2]*t];
      leash[i](prev,next);
      prev=next;
    }
    refresh();
  }
  return {mesh,pose};
}

export function createAnimals(scene: Scene, white: Material) {
  const birds = flocks.flatMap((_,i)=>[whiteIbis(scene,white,i*2), whiteIbis(scene,white,i*2+1)]);
  const launch = flocks.map(()=>-1);
  const dog = terrier(scene,white);
  let lastClock = -1, lastWalker = -1, lastReduced = false;
  function update(clock: number, walkerTime: number, x: number, z: number, reduced: boolean) {
    for (let i=0;i<flocks.length;i++) {
      const site = flocks[i], distance = Math.hypot(x-site.x,z-site.z);
      if (launch[i]<0 && distance<site.trigger && clock>lastClock) launch[i]=clock;
      if (distance>140 && launch[i]>=0 && clock-launch[i]>45) launch[i]=-1;
      const elapsed = launch[i]<0 ? 0 : clock-launch[i];
      for(let j=i*2;j<i*2+2;j++) {
        const bird = birds[j];
        const nearby = distance<85 || (elapsed>0 && elapsed<58);
        if (!nearby || elapsed>58) { bird.mesh.setEnabled(false); continue; }
        if (clock===lastClock && reduced===lastReduced && bird.mesh.isEnabled()) continue;
        const p = ibisPose(j,clock,elapsed);
        const visible = Math.hypot(p.x-x,p.z-z)<375;
        bird.mesh.setEnabled(visible);
        if (visible) bird.pose(p,reduced);
      }
    }
    const pair = dogWalk(walkerTime);
    const near = Math.hypot(pair.walker.x-x,pair.walker.z-z)<73;
    if (near && (!dog.mesh.isEnabled() || walkerTime!==lastWalker || reduced!==lastReduced)) dog.pose(pair,reduced);
    dog.mesh.setEnabled(near);
    lastClock = clock;
    lastWalker = walkerTime;
    lastReduced = reduced;
  }
  return { update, dispose() { for (const b of birds)b.mesh.dispose(); dog.mesh.dispose(); } };
}
