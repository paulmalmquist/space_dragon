import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import type { Scene } from '@babylonjs/core/scene';
import { BREAKUP, smooth } from '../launch-timing';

/** An original live broadcast on the in-world monitor. Static pad and sky
 * are cached. During liftoff only this small display redraws, at most 24 Hz. */
export function launchFeed(scene: Scene) {
  const texture = new DynamicTexture('home.launch', {width:768,height:432},scene,false);
  const feed = texture.getContext() as unknown as CanvasRenderingContext2D;
  const background=document.createElement('canvas');
  background.width=768; background.height=432;
  const c=background.getContext('2d')!;
  c.scale(1.5,1.5);
  const sky=c.createLinearGradient(0,0,0,264);
  sky.addColorStop(0,'#071228'); sky.addColorStop(.62,'#436686');
  sky.addColorStop(.89,'#fb9463'); sky.addColorStop(1,'#ffda86');
  c.fillStyle=sky; c.fillRect(0,0,512,288);
  let seed=1843;
  const random=()=> (seed=seed*16807%2147483647)/2147483647;
  for (let i=0;i<167;i++) {
    c.fillStyle='rgba(235,244,255,'+(random()*.7)+')';
    const size=.4+random()*1.1;
    c.fillRect(random()*512,random()*137,size,size);
  }
  for (let i=0;i<240;i++) {
    const x=random()*512, y=158+random()*80;
    c.fillStyle=i%3?'#f9c9a926':'#37506229';
    c.beginPath(); c.ellipse(x,y,4+random()*34,.3+random()*1.5,-.055,0,Math.PI*2); c.fill();
  }
  c.fillStyle='#0b1926'; c.fillRect(0,252,512,36);
  for (let i=0;i<155;i++) {
    const x=random()*512;
    c.fillStyle='#142133'; c.fillRect(x,238+random()*12,random()*16,21);
    c.fillStyle=i%4?'#ffd187':'#96bbc8'; c.fillRect(x,251+random()*13,random()*4,1);
  }
  c.fillStyle='#0a1521';
  for (const x of [140,187,207,317,385]) {
    const y=x===187||x===207?38:91+random()*54;
    c.fillRect(x,y,3,257-y); c.fillRect(x+1,y-20,1,20);
    c.fillStyle='#ff7551'; c.fillRect(x,y-20,2,2); c.fillStyle='#0c141b';
  }
  c.strokeStyle='#0a1523'; c.lineWidth=2;
  for(let i=0;i<12;i++){
    const y=38+i*17;
    c.fillRect(180,y,34,4);
    c.beginPath();c.moveTo(188,y); c.lineTo(209,y+18); c.moveTo(209,y); c.lineTo(188,y+18); c.stroke();
    c.fillStyle='#fdc592';c.fillRect(181,y,4,1);c.fillStyle='#0b1926';
  }
  c.fillRect(150,233,186,22); c.fillRect(165,227,157,12);
  c.fillRect(211,84,38,6); c.fillRect(211,155,36,8);
  const cloud=Array.from({length:110},(_,i)=>({sign:i%2?1:-1, dx:random()*177, rise:random()*48,
    size:7+random()*25, drift:random()*10, color:i%4===0?'#fdb26f36':i%3===0?'#fcd6bf60':'#fff2d74d'}));
  let last=-2;
  const paint=(time:number|null)=>{
    const frame=time===null?-1:Math.min(Math.floor(BREAKUP*24),Math.floor(time*24));
    if (frame===last) return;
    last=frame;
    const t=Math.max(0,frame/24), blaze=smooth(t/.23), rise=98*t*t;
    feed.setTransform(1,0,0,1,0,0); feed.drawImage(background,0,0);
    feed.setTransform(1.5,0,0,1.5,0,0);
    feed.save(); feed.translate(0,-rise);
    const body=feed.createLinearGradient(240,0,276,0);
    for (const [i,s] of [[0,'#a0a4ad'],[.28,'#fff8e5'],[.58,'#fffdf7'],[.9,'#aab2c5'],[1,'#737b86']] as const) body.addColorStop(i,s);
    feed.fillStyle=body;
    feed.beginPath(); feed.moveTo(241,214); feed.lineTo(241,78);
    feed.quadraticCurveTo(238,48,258,26);feed.quadraticCurveTo(278,48,275,78);feed.lineTo(275,214);feed.fill();
    feed.fillStyle='#253044';feed.fillRect(241,108,34,12);feed.fillRect(244,211,28,15);
    feed.fillStyle='#eb8747';feed.fillRect(241,81,34,4);
    for(const x of [224,276]){
      feed.fillStyle='#ece1d4';feed.fillRect(x,147,16,69);
      feed.beginPath();feed.moveTo(x,147);feed.lineTo(x+8,126);feed.lineTo(x+16,147);feed.fill();
      feed.fillStyle='#243342';feed.fillRect(x,210,16,13);
    }
    if(t>0){
      feed.globalCompositeOperation='lighter';
      for (const x of [232,258,284]) {
        const fire=feed.createRadialGradient(x,224,1,x,225,46+blaze*32);
        fire.addColorStop(0,'#fff8d6');fire.addColorStop(.25,'#ffb552ce');fire.addColorStop(1,'#fa6a1b00');
        feed.fillStyle=fire;feed.globalAlpha=blaze;feed.fillRect(x-85,160,170,150);
        feed.fillStyle='#fffce9';feed.beginPath();feed.moveTo(x-6,223);feed.lineTo(x+6,223);
        feed.lineTo(x,224+blaze*(70+Math.sin(frame*1.5)*12));feed.fill();
      }
    }
    feed.restore();
    const spread=smooth(t/.84);
    for (const p of cloud) {
      const r=p.size*spread;
      feed.fillStyle=p.color; feed.beginPath();
      feed.ellipse(258+p.sign*(p.dx*spread+p.drift),247-spread*p.rise,r*1.45,r,0,0,Math.PI*2);feed.fill();
    }
    feed.fillStyle='#ff7258'; feed.beginPath();feed.arc(23,23,5,0,Math.PI*2);feed.fill();
    feed.fillStyle='#f6f7fc';feed.font='bold 13px sans-serif';feed.fillText('LIVE',35,28);
    feed.font='bold 12px monospace';feed.fillText(frame<0?'T − 00:00:10':'T + 00:00:00',408,28);
    // Packet loss breaks the last picture into strips before the signal takes over.
    if(t>.61) {
      feed.fillStyle='#7df6ff50';
      for(let i=0;i<9;i++){
        const y=(i*59+frame*31)%285;
        feed.drawImage(background,0,y*1.5,768,8,Math.cos(i*24+frame)*48,y,512,5);
        feed.fillRect(0,y+4,512,.85);
      }
    }
    texture.update();
  };
  paint(null);
  return {texture, paint};
}
