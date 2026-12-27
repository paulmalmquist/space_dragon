import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial';
import type { Scene } from '@babylonjs/core/scene';

type Paint = CanvasRenderingContext2D;
const TAU = Math.PI * 2;

function disc(c: Paint, x: number, y: number, r: number, color: string) {
  c.fillStyle = color;
  c.beginPath(); c.arc(x,y,r,0,TAU); c.fill();
}

function star(c: Paint, x: number, y: number, r: number, color: string) {
  c.fillStyle = color;
  c.beginPath();
  for(let i=0; i<10; i++) {
    const a = i * TAU / 10 - Math.PI/2, d = r * (i%2 ? .46 : 1);
    c.lineTo(x + Math.cos(a)*d, y + Math.sin(a)*d);
  }
  c.closePath(); c.fill();
}

function seed() {
  let value = 327;
  return () => (value = value * 16807 % 2147483647) / 2147483647;
}

/** The oak planks, reading circle and furniture contacts share one ground
 * texture. Coordinates are in metres from the middle of the rug. */
function readingCircle(c: Paint) {
  const rand = seed();
  c.setTransform(160,0,0,-160,768,512);
  c.fillStyle = '#9b6b48'; c.fillRect(-5,-7,10,11);
  for(let row = -34; row <= 16; row++) {
    for(let i = -3; i < 3; i++) {
      const x = i * 2.2 + .75 * (row%3), y = row * .2;
      c.fillStyle = ['#d39c6c','#d7a571','#e6b887','#d9aa7a'][Math.floor(rand()*4)];
      c.fillRect(x, y, 2.196, .197);
      for(let j=0;j<10;j++) {
        c.fillStyle = j%2 ? '#5241390d' : '#fffbf315';
        c.fillRect(x+rand()*.76, y+.196*rand(), rand()*1.38, .002+rand()*.007);
      }
    }
  }
  function shade(x:number, y:number, w:number, h:number, depth:number) {
    c.save();
    c.translate(x,y); c.scale(w,h);
    const shadow = c.createRadialGradient(0,0,0,0,0,1);
    shadow.addColorStop(0,'#261423'); shadow.addColorStop(.56,'#361723ae'); shadow.addColorStop(1,'#411f2200');
    c.fillStyle = shadow; c.globalAlpha = depth; c.fillRect(-1,-1,2,2); c.restore();
  }
  disc(c,.015,-.04,2.14,'#47251765'); disc(c,0,0,2.115,'#133846');
  disc(c,0,0,2.089,'#f8d397'); disc(c,0,0,2.06,'#2e6b7b');
  disc(c,0,0,1.77,'#efdca9'); disc(c,0,0,1.75,'#244f62');
  for(let i=0;i<32;i++){
    const a=TAU*i/32;
    c.save(); c.rotate(a); c.translate(0,1.92);
    const col=['#ffc55a','#a7dfca','#ff8c65','#fce3ae'][i%4];
    if(i%4===0) star(c,0,0,.122,col);
    if(i%4===1) disc(c,0,0,.086,col);
    if(i%4===2) c.fillRect(-.072,-.072,.144,.144);
    if(i%4===3) {
      c.fillStyle=col; c.beginPath(); c.moveTo(0,.102); c.lineTo(-.084,-.073); c.lineTo(.084,-.073); c.fill();
    }
    c.restore();
  }
  for(let i=0;i<104;i++){
    const x=rand()*3.5-1.75, y=rand()*3.5-1.75;
    if(Math.hypot(x,y)<1.68) star(c,x,y,.011+rand()*.036,'#ffe5b992');
  }
  c.lineWidth=.01; c.strokeStyle='#a5ecdc9c'; c.setLineDash([.035,.036]);
  for(const r of [.92,1.48]){
    c.beginPath(); c.arc(0,0,r,0,TAU); c.stroke();
  }
  c.setLineDash([]);
  for(const [x,y] of [[-.67,-.64],[1.45,.31],[-1.43,.31]]) {
    disc(c,x,y,.137,x<0?'#f59978':'#ffd25d');
    c.strokeStyle='#fbe4b4'; c.lineWidth=.017;
    c.beginPath(); c.ellipse(x,y,.22,.043,-.42,0,TAU); c.stroke();
  }
  // Woven flecks on the rug, kept subtle when sampled close to grazing.
  for(let i=0;i<6200;i++){
    const x=rand()*4.2-2.1, y=rand()*4.2-2.1;
    if(x*x+y*y>4.3)continue;
    c.fillStyle=i%2?'#ffeee51b':'#05141e24'; c.fillRect(x,y,.014,.005);
  }
  shade(.16,.36,1.03,.53,.66);
  shade(.02,.39,.78,.37,.91);
  shade(0,2.84,2.37,1.06,.99);
  for(const side of [-1,1]) {
    shade(side*3.17,2.81,2.5,1.07,.89);
    shade(side*3.08,.23,1.3,.84,.63);
    for(const a of [-.396,.396])for(const b of [-.396,.396])
      shade(side*3.08+a,.23+b,.154,.112,.84);
    for(const dx of [-.82,.78]) {
      shade(side*3.08+dx,.27,.47,.49,.6);
      for(const a of [-.17,.17])for(const b of [-.17,.17])shade(side*3.08+dx+a,.27+b,.09,.085,.84);
    }
  }
}

/** Painted landscape framing the central cubby, and original paper
 * drawings on the cork board. Set dimensions 6 × 3.2 metres, left edge -1.25. */
function mural(c: Paint) {
  const rand = seed();
  c.fillStyle='#f8ebd3'; c.fillRect(0,0,1200,640);
  c.save(); c.beginPath(); c.arc(250,318,234,Math.PI,TAU); c.lineTo(484,637); c.lineTo(16,637); c.clip();
  const sky=c.createLinearGradient(0,80,0,312);
  sky.addColorStop(0,'#2b6380'); sky.addColorStop(.75,'#8bcfcb'); sky.addColorStop(1,'#f8c08f');
  c.fillStyle=sky; c.fillRect(0,0,500,640);
  for(let i=0;i<35;i++) star(c,rand()*492,82+rand()*205,rand()*5+1,'#fff9e4c9');
  disc(c,254,201,74,'#ffe7a72e');disc(c,254,201,60,'#ffe7a753');disc(c,254,201,48,'#ffdb88');
  for(let i=0;i<3;i++){
    c.fillStyle=['#e89d76','#ad5b51','#185268'][i];
    c.beginPath(); c.moveTo(0,640);
    for(let x=0;x<=500;x++)c.lineTo(x,251+29*i+Math.sin(.017*x+1.3*i)*21+Math.cos(.036*x-i)*10);
    c.lineTo(500,640); c.fill();
  }
  c.restore();
  // Draw a sky map and small handmade pictures, no school names or logos.
  c.fillStyle='#a97551';c.fillRect(535,107,605,318);
  for(let i=0;i<3300;i++){
    c.fillStyle=i%2?'#fcd9b435':'#4a2f1f39';c.fillRect(536+rand()*598,109+rand()*311,2,2);
  }
  for(let i=0;i<4;i++){
    c.save(); c.translate(630+i*139,258+Math.sin(i*5)*14); c.rotate([.108,-.08,.035,-.064][i]);
    c.fillStyle='#35191159'; c.fillRect(-56,-76,121,166);
    c.fillStyle=['#fff6df','#134164','#fbf4dd','#ededd9'][i]; c.fillRect(-60,-82,120,164);
    c.save();c.beginPath();c.rect(-60,-82,120,164);c.clip();
    if(i===0) {
      for(let j=0;j<5;j++){
        c.lineWidth=10; c.strokeStyle=['#fc654e','#faa226','#fbdb4d','#42ae82','#4c8adb'][j];
        c.beginPath(); c.arc(1,12,59-10*j,Math.PI,TAU);c.stroke();
      }
      for(const x of [-52,-23,34,54]) disc(c,x,15,17,'#b4dce3');
    } else if(i===1) {
      for(let j=0;j<12;j++) star(c,rand()*120-60,rand()*154-77,6,'#f5d771');
      c.rotate(.48); c.fillStyle='#ff8655'; c.beginPath(); c.moveTo(-32,35); c.lineTo(0,-23); c.lineTo(32,35); c.fill();
      c.fillStyle='#fff0cd'; c.beginPath(); c.ellipse(0,-7,16,44,0,0,TAU); c.fill();
      disc(c,0,-15,10,'#68bdd7');star(c,0,49,15,'#fba452');
    } else if(i===2) {
      c.fillStyle='#629a4b'; c.fillRect(-4,0,8,80);
      for(let j=0;j<8;j++) disc(c,29*Math.cos(j*TAU/8),-12+29*Math.sin(j*TAU/8),15,'#f0654a');
      disc(c,0,-12,20,'#ffce60');
    } else {
      disc(c,41,-56,24,'#ffbe48');c.fillStyle='#7cc5bf';c.fillRect(-60,45,120,39);
      for(const x of [-28,13,36]){
        c.fillStyle=x===13?'#f46e44':'#1e759b'; c.beginPath();c.moveTo(x,0);c.lineTo(x-22,40);c.lineTo(x+22,40);c.fill();
      }
    }
    c.restore();
    disc(c,1,-73,4,'#843323'); disc(c,0,-74,3,'#f45738');
    c.restore();
  }
}

export function classroomLight(scene: Scene) {
  function surface(name:string,w:number,h:number,paint:(c:Paint)=>void) {
    const texture=new DynamicTexture('preschool.'+name,{width:w,height:h},scene,true);
    paint(texture.getContext() as unknown as Paint);
    texture.update(false);
    return texture;
  }
  const material = new ShaderMaterial('preschool.daylight',scene,{
    vertexSource:`
      precision highp float;
      attribute vec3 position,normal;
      attribute vec4 color;
      uniform mat4 world,worldViewProjection;
      varying vec3 p,n,base;
      void main(){
        p=(world*vec4(position,1.)).xyz;
        n=mat3(world)*normal;
        base=pow(max(vec3(.00001),color.rgb),vec3(.454545));
        gl_Position=worldViewProjection*vec4(position,1.);
      }`,
    fragmentSource:`
      precision highp float;
      varying vec3 p,n,base;
      uniform sampler2D rug,paint;
      uniform float glow;
      float box(vec2 q,vec2 r,float w){
        vec2 mask=1.-smoothstep(r-w,r+w,abs(q));
        return mask.x*mask.y;
      }
      void main(){
        vec3 col=base;
        vec3 N=normalize(n);
        bool ground=abs(p.y)<.0015&&abs(N.y)>.92;
        if(ground)col=texture2D(rug,(vec2(p.x,-p.z)+vec2(4.8,3.2))/9.6).rgb;
        if(abs(p.z-3.)<.0015 && p.x>=-1.25 && abs(N.z)>.92)
          col=texture2D(paint,vec2((p.x+1.25)/6.,1.-p.y/3.2)).rgb;
        // A single courtyard window casts diagonal light, with two mullions
        // and a transom. Compute the footprint on each surface in world space.
        vec3 sun=normalize(vec3(-.92,.79,1.));
        vec2 uv=p.xy+(3.-p.z)*vec2(-.92,.79)-vec2(-2.85,1.84);
        float direct=box(uv,vec2(1.57,1.07),.055);
        direct*=smoothstep(0.,.085,abs(abs(uv.x)-.53))*smoothstep(0.,.082,abs(uv.y-.42));
        float sunSide=clamp(dot(N,sun),0.,1.);
        float window=1./(.97+length((p-vec3(-2.83,1.89,2.95))*vec3(.46,.48,.41)));
        float ambient=.67+.115*N.y-.055*N.z+.24*window-.052*N.x;
        float rim=max(0.,dot(N,normalize(vec3(1.,.56,-.24))));
        float ceiling=smoothstep(2.97,3.18,p.y);
        vec3 lit=col*(vec3(.96,.966,1.046)*ambient+vec3(1.,.94,.82)*(.07*rim+.23*window));
        lit += (.5*col+vec3(.14))*vec3(1.,.91,.64)*direct*(.23+.95*sunSide);
        // Soft contact and the darkening under the cornice. The back of each
        // cubby is deeper and cooler than the lit strips of birch around it.
        float corners=max(smoothstep(4.3,4.77,abs(p.x)),smoothstep(2.53,3.08,p.z));
        if(ground)lit*=1.-.59*corners;
        else lit*=1.-.21*ceiling*corners-.29*(1.-smoothstep(0.,.25,p.y));
        if(abs(p.x)<1.24 && p.z>2.33 && p.y<1.61)lit*=1.-.54*smoothstep(2.38,2.78,p.z);
        if(p.z>3.25 || p.x < -4.91){
          lit=col*(.91+.22*max(N.y,0.))+.055;
          lit=mix(lit,vec3(1.,.974,.85),smoothstep(3.3,20.,max(p.z,-p.x))*.58);
        }
        float lamp=1./(1.+12.*dot(p-vec3(0.,.59,.29),p-vec3(0.,.59,.29)));
        lit+=vec3(.065,.54,.64)*lamp*glow;
        if(max(max(base.r,base.g),base.b)>1.07)lit=base;
        gl_FragColor=vec4(lit,1.);
      }`,
  },{attributes:['position','normal','color'],uniforms:['world','worldViewProjection','glow'],samplers:['rug','paint']});
  material.setTexture('rug',surface('rug',1536,1536,readingCircle));
  material.setTexture('paint',surface('paint',1200,640,mural));
  material.backFaceCulling=false;
  return material;
}
