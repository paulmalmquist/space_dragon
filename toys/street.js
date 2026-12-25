// A six-beat music box. No grade or deadline. The gold offer and grown-up
// assistance are separate actions; only a deliberate step back takes the offer.
function streetToy() {
  const stalls = Array(6).fill('grey'), litAt = Array(6).fill(-10);
  const byHand = new Set();
  const colors = ['#ff7b73','#9eda6c','#52dec9','#59bcff','#bd99ff','#ff8cc7'];
  const pitches = [392,493.88,587.33,783.99,659.25,493.88];
  const ink = '#21213c', cream = '#fff5d5', gold = '#ffc349';
  const x = i => 100 + 152*i;
  let index = 0, clock = 0, walker = x(0), beat = -1, nextBeat = 0;
  let stepping = -1, autoWalk = false, nudge = -10;
  const finished = () => !stalls.includes('grey');
  const offering = () => stalls[index] === 'grey' && byHand.size >= 2;
  function ring(i) {
    const hz = pitches[i];
    tone(hz, .5, .09, 0, i%2 ? 'triangle' : 'sine');
    tone(hz * (2 + i/100), .24, .027, .015);
    tone(hz/2, .43, .042, .035);
    litAt[i] = clock;
  }
  function fix(i, kind) {
    const wasDone = finished();
    autoWalk = false;
    stepping = -1;
    index = i;
    if (kind === 'helper') {
      stepping = i;
      stalls[i] = 'gold';
      litAt[i] = clock;
    } else {
      if (kind === 'self') byHand.add(i);
      stalls[i] = 'color';
      ring(i);
    }
    if (wasDone) return;
    if (finished()) {
      autoWalk = true;
      nextBeat = clock + 1.2;
      return;
    }
    // Wrap so out-of-order repairs and replays can never strand the player.
    do index = (index+1)%6; while (stalls[index] !== 'grey');
  }
  function press(key) {
    if (key === 'act') return fix(index, 'self');
    if (key === 'left' && offering()) return fix(index, 'helper');
    index = (index + (key === 'left' ? 5 : 1))%6;
    stepping = -1;
    nudge = clock;
    autoWalk = false;
    if (stalls[index] === 'color') ring(index);
  }
  function tick(dt) {
    clock += dt;
    if (stepping !== -1 && clock - litAt[stepping] > .86) stepping = -1;
    if (finished() && clock >= nextBeat) {
      beat = (beat + 1)%6;
      if (autoWalk) index = beat;
      if (stalls[beat] === 'color') ring(beat);
      else litAt[beat] = clock; // the pendulum still crosses the empty beat
      if (beat === 5) autoWalk = false;
      nextBeat = clock + .82;
    }
    const target = stepping === -1 ? x(index) : x(stepping)-61;
    walker += (target-walker)*(1-Math.exp(-dt*8));
  }

  // Paper cut-outs in a little night market.
  function poly(fill, ...points) {
    ctx.beginPath();
    for (let i=0; i<points.length; i+=2) ctx.lineTo(points[i],points[i+1]);
    ctx.closePath(); ctx.fillStyle=fill; ctx.fill();
  }
  function star(a,b,r,c) {
    const d=r*.29;
    poly(c,a-r,b,a-d,b-d,a,b-r*1.18,a+d,b-d,a+r,b,a+d,b+d,a,b+r*1.18,a-d,b+d);
  }
  function face(a,b,scale) {
    const blink = Math.sin(clock*2.14+a)>.993 ? .22 : 1;
    for (const side of [-1,1]) {
      oval(a+side*11*scale,b,3*scale,4*scale*blink,ink);
      oval(a+side*17*scale,b+7*scale,4*scale,2.7*scale,'#ff776d');
    }
    ctx.beginPath();
    ctx.arc(a,b+3*scale,4.3*scale,.18,Math.PI-.18);
    ctx.lineWidth=2*scale; ctx.strokeStyle=ink; ctx.stroke();
  }
  function backdrop() {
    const sky = ctx.createLinearGradient(0,0,0,395);
    sky.addColorStop(0,'#1d244c'); sky.addColorStop(.6,'#74547d'); sky.addColorStop(1,'#d38483');
    ctx.fillStyle=sky; ctx.fillRect(0,0,960,540);
    glow(787,77,92,'#fac578'); circle(787,77,31,cream);
    for (let i=0; i<52; i++) {
      star((i*173)%956, 8+(i*233)%220, 1.7+Math.sin(i+clock)*1.4,cream);
    }
    for (let i=0;i<18;i++) {
      const a = i*56-14, b = 184+Math.sin(i*2.43)*52;
      const house = i%2 ? '#373861' : '#454266';
      box(a,b,59,230,2,house);
      poly(house,a-8,b,a+29,b-28,a+66,b);
      for(let j=0;j<3;j++) box(a+8+j*14,b+10,7,13,3,(i+j)%3?'#605575':'#f5b789');
    }
    // Drooping string lights above the roofs.
    for(let i=0;i<30;i++) {
      const a=i*32, y=k=>15+38*Math.abs(Math.sin(k*Math.PI/15));
      line(a,y(i),a+32,y(i+1),2,ink);
      line(a,y(i),a,y(i)+9,3,ink);
      glow(a,y(i)+11,17,'#ffbc52'); circle(a,y(i)+11,4,cream);
    }
    box(0,367,960,175,0,'#30395b');
    for (let i=0;i<5;i++) for(let j=0;j<11;j++) {
      box(j*99-(i%2)*49,379+i*36,93,30,9,(i+j)%3 ? '#404666' : '#464a6d');
    }
    box(0,371,960,16,0,'#938192');
    box(0,371,960,5,0,'#d2a39b');
  }
  function booth(i) {
    const age = clock-litAt[i], grey = stalls[i]==='grey', gilded = stalls[i]==='gold';
    const lively = !grey && !gilded;
    const active = i===index && stepping<0;
    const bounce = Math.max(0,1-age/.66);
    // B drains pigment through the artwork as the helper lands. In A the
    // awning changes directly to gold, with no clue about its missing note.
    const draining = gilded && variant==='B' && stepping===i;
    const edge = 150 + Math.max(0,age-.11)*340;
    let accent = grey ? '#9397ab' : gilded ? gold : colors[i];
    const light = grey ? '#cccdda' : gilded ? '#ffed9c' : cream;
    ctx.save(); ctx.translate(x(i),0);
    oval(0,375,77,14,'#241f4066');
    if (!grey || active) glow(0,263,110,active ? '#ffdd86' : accent);
    if (draining) {
      accent = ctx.createLinearGradient(0,edge-5,0,edge+12);
      accent.addColorStop(0,gold);
      accent.addColorStop(1,colors[i]);
    }
    box(-59,206,118,164,11,ink);
    box(-54,210,108,156,9,accent);
    box(-46,226,92,86,9,grey?'#545773':'#4b3355');
    // Different ears and feathers give each singer a silhouette.
    const y = 286 + 2*Math.sin(i*2+clock*2) - (gilded ? 0 : 19*bounce);
    const coat = grey ? '#a8aabb' : accent;
    for (const side of [-1,1]) {
      if (i%3===0) poly(coat,side*30,y,side*30,y-39,side*6,y-23);
      if (i%3===1) oval(side*14,y-21,8,20,coat);
      if (i%3===2) circle(side*22,y-17,12,coat);
    }
    oval(0,y+8,32,34,coat);
    oval(0,y+3,26,20,light);
    face(0,y,1);
    box(-62,309,124,14,5,ink); box(-61,307,122,11,4,light);
    for(let j=-2;j<=2;j++) box(j*19-8,326,16,33,4,'#2d163126');
    star(0,342,12,light);
    // Striped cloth awning and scalloped hem.
    box(-69,215,138,30,12,'#26163157');
    for (let j=-3;j<=3;j++) {
      const fill = j%2 ? accent : light;
      poly(fill,j*15-8,174,j*15+8,174,j*20+10,221,j*20-10,221);
      box(j*20-10,214,20,20,10,fill);
    }
    box(-55,169,110,9,4,accent);
    if (lively && age<1) {
      const b = 146-age*60, a = 11*Math.sin(age*5);
      oval(a,b,12,9,accent); line(a+9,b,a+9,b-29,6,accent);
      line(a+9,b-29,a+20,b-23,6,accent);
      for (let j=0;j<7;j++) star(62*Math.cos(j*2),b+35*Math.sin(j*2),6*(1-age),cream);
    }
    if (draining && age>.35) {
      const t = (age-.35)/.51;
      for(let j=-3;j<=3;j++) circle(15*j,369+t*(67-j*j*5),8*Math.max(0,1-t),colors[i]);
    }
    if (active && !finished()) {
      const b=139+6*Math.sin(clock*4);
      if (!offering()) { glow(0,b,38,'#fff2bc'); star(0,b,18,cream); }
      poly(cream,-11,385,11,385,0,398);
    }
    if (finished() && beat===i) {
      const b = 411;
      glow(0,b,41,'#faf1a2'); circle(0,b,10,cream);
    }
    ctx.restore();
  }
  function helper(i, touching) {
    const a=x(i), b=touching ? 130+Math.sin(Math.PI*(clock-litAt[i])/.87)*41 : 118+5*Math.sin(clock*4);
    glow(a,b,69,'#ffb52d');
    for (const s of [-1,1]) {
      oval(a+s*31,b+Math.sin(clock*12)*5,16,9,cream);
      circle(a+s*19,b+22,8,gold);
    }
    box(a-27,b-25,54,49,20,gold);
    box(a-21,b-13,42,30,14,cream);
    face(a,b-2,.76);
    star(a,b-30,10,cream);
    if (!touching) {
      const left = a-58+Math.sin(clock*4)*4;
      line(left,b,left+17,b,7,gold);
      poly(gold,left+5,b-12,left+5,b+12,left-11,b);
    }
  }
  function draw() {
    ctx.save(); ctx.lineCap='round'; ctx.lineJoin='round';
    backdrop();
    stalls.forEach((_,i)=>booth(i));
    if (stepping>=0) helper(stepping,true);
    else if (offering()) helper(index,false);
    const walk = Math.abs(walker-x(index))>2;
    const bob = walk ? Math.sin(clock*22)*4 : Math.sin(clock*3)*2;
    const b=459+bob-10*Math.max(0,1-(clock-nudge)*3);
    oval(walker,503,45,9,'#241f408f');
    for(const s of [-1,1]) {
      oval(walker+s*14,495+s*bob,11,7,ink);
      oval(walker+s*28,b+10+s*bob,9,11,cream);
    }
    box(walker-26,b-9,52,43,15,'#22baa9');
    box(walker-28,b-2,56,11,6,'#ff6b65');
    box(walker-34,b-49,68,51,21,'#7cebd2');
    box(walker-27,b-39,54,37,17,cream);
    face(walker,b-24,1.13);
    star(walker,b-50,12,gold);
    ctx.restore();
  }
  return {
    get phase() { return finished() ? 'song' : offering() ? 'offer' : 'fix'; },
    get index() { return index; }, stalls, draw, tick, press, release() {},
    help() {
      const next = stalls.indexOf('grey');
      fix(next>=0 ? next : index,'assisted');
    },
    tap(a,b) {
      if (offering() && Math.abs(a-x(index))<78 && b<169) press('left');
      else fix(Math.max(0,Math.min(5,Math.round((a-100)/152))),'self');
    },
  };
}
