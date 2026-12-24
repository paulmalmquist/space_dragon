// A lantern walk. Early releases keep every step. The last wave has no deadline.
function handToy() {
  let phase = 'meet', t = 0, now = 0, steps = 0, leg = 0, held = false;
  let pulse = 0, reply = -1, assisted = false;
  const {sin, cos} = Math;
  const clip = x => Math.min(1, Math.max(0, x));
  const ease = x => clip(x) ** 2 * (3 - 2 * clip(x));
  const chime = (...notes) => notes.forEach((hz,i) => tone(hz, .54, .05, i * .17));

  function go(next) {
    phase = next;
    t = 0;
    if (phase === 'walk') chime(392, 494, 587);
    if (phase === 'gap') chime(659, 784);
    if (phase === 'dark') chime(440, 330, 262);
    if (phase === 'light') chime(523, 784, 1047);
    if (phase === 'wobble') {
      assisted = false;
      chime(440, 415, 440);
    }
    if (phase === 'beam' || phase === 'together') chime(523, 659, 784, 1047);
    if (phase === 'sail') chime(392, 494, 587, 784, 988);
  }

  function separate() {
    if (phase === 'walk') go('meet');
    else if (phase === 'gap') go('dark');
  }

  function press(key) {
    if (key !== 'act' || held) return;
    held = true;
    pulse = 1;
    if (phase === 'meet') go('walk');
    else if (variant === 'B' && (phase === 'walk' || phase === 'gap')) separate();
    else if (phase === 'wobble' && !assisted) {
      assisted = true;
      chime(523, 659);
    } else tone(phase === 'dark' ? 262 : 784, .36, .04);
  }

  function release(key) {
    if (key !== 'act' || !held) return;
    held = false;
    if (variant === 'A') separate();
  }

  function tick(dt) {
    now += dt;
    t += dt;
    pulse = Math.max(0, pulse - dt);
    switch (phase) {
      case 'walk':
        steps += dt;
        if (steps >= 6 - 1e-8) { steps = 6; go('gap'); }
        break;
      case 'dark': if (t >= 3) go('light'); break;
      case 'light': if (t >= 3) go('wobble'); break;
      case 'wobble': if (t >= 6) go(assisted ? 'together' : 'beam'); break;
      case 'together':
      case 'beam':
        if (t >= 4) go(++leg === 2 ? 'sail' : 'wobble');
        break;
      case 'sail': if (t >= 13) go('wave'); break;
      case 'wave':
        if ((held || pulse > .25) && (reply < 0 || t - reply > 1.7)) {
          reply = t;
          chime(1047, 784);
        }
        break;
    }
  }

  function help() {
    if (phase === 'meet' || phase === 'walk') { steps = 6; go('gap'); }
    else if (phase === 'gap') go('dark');
    else if (phase === 'wobble') { assisted = true; go('together'); }
    else if (phase === 'beam' || phase === 'together') tick(4 - t);
    else if (phase === 'light') go('wobble');
    else if (phase === 'sail') go('wave');
    else if (phase === 'wave') pulse = 1;
  }

  function path(d, color) {
    ctx.fillStyle = color;
    ctx.fill(new Path2D(d));
  }
  function at(x, y, s, a, fn) {
    ctx.save();
    ctx.translate(x,y);
    ctx.rotate(a);
    ctx.scale(s,s);
    fn();
    ctx.restore();
  }
  function star(x, y, s, color = '#fff2b8') {
    at(x, y, s, 0, () => path('M0 -1 Q.1 -.1 .72 0 Q.1 .1 0 1 Q-.1 .1 -.72 0 Q-.1 -.1 0 -1', color));
  }
  function heart(x,y,s) {
    at(x,y,s,0, () => path('M0 15 C-42 -12 -9 -28 0 -12 C9 -28 42 -12 0 15', '#ff847a'));
  }
  function sky(scroll) {
    const sky = ctx.createLinearGradient(0,0,0,375);
    sky.addColorStop(0, '#111339');
    sky.addColorStop(.55, '#265078');
    sky.addColorStop(1, '#6fc1bd');
    ctx.fillStyle = sky;
    ctx.fillRect(0,0,960,540);
    glow(605,94,166,'#ffdd89');
    circle(605,94,49,'#fff3cb');
    circle(584,80,39,'#26385b');
    for (let i=0; i<57; i++) {
      const x = i*127%960, y = i*i*71%227;
      if (Math.hypot(x-605,y-94) < 65) continue;
      if (i%4) circle(x,y,1.3,'#bde8ea');
      else star(x,y,5 + 2*sin(now*2+i));
    }
    for (let j=0; j<2; j++) {
      const color = j ? '#155365' : '#37768c';
      for (let i=0;i<15;i++) {
        const x= i*96 - (scroll*(j ? .2 : .08))%288;
        const y=205 + 43*sin(i*2.094 + j*4) + j*55;
        oval(x,y+141,65,141,color);
        line(x,y+35,x,342,7,j?'#19475a':'#396780');
        line(x,y+98,x-25,y+61,5,j?'#19475a':'#396780');
        line(x,y+128,x+30,y+89,5,j?'#19475a':'#396780');
      }
    }
    // Still water behind the bank, with little shards of moonlight.
    box(0,318,960,222,0,'#225e77');
    for (let i=0;i<64;i++) {
      const x=i*53%960+sin(now+i)*8, y=323+i*67%219;
      box(x,y,15+i%6*7,3,2,'#4488a1');
      if (i<25) box(594+sin(i*5)*28+cos(now+i)*12,324+i*8,14+i%4*7,3,2,'#e7dca7');
    }
  }

  function bank(edge,scroll) {
    box(-100,350,edge+100,210,45,'#0d2942');
    box(-100,350,edge+100,98,45,'#156066');
    box(-100,360,edge+92,71,35,'#368279');
    for (let i=0; i<30; i++) {
      const x= i*45 - scroll%225;
      if (x>edge-33) continue;
      oval(x,370+i*53%51,7+i%5,2,'#216b6a');
      const y=452+13*cos(i*1.26);
      for (let j=-1;j<=1;j++) {
        at(x,y,1,j*.65,()=>oval(0,-17,8,22,j?'#125268':'#1b6670'));
      }
      if (i%5===0) {
        line(x,y-8,x,y-36,3,'#4f9e8f');
        circle(x,y-37,6,'#ffc878');
        circle(x+8,y-27,4,'#ff9478');
      }
    }
    for (let i=0;i<23;i++) {
      const x= i*137%998 + sin(i+now)*13;
      const y= 215+i*83%273+cos(now*1.3+i)*12;
      const r=2+sin(i+now*2);
      glow(x,y,r*6,'#ffe277');
      circle(x,y,r,'#ffefae');
    }
  }

  function gate(x, lift) {
    at(x,395,1,0,()=>{
      box(-91,-85,182,88,4,'#101c36');
      box(-86,-132,172,135,42,'#101c36');
      for (const side of [-1,1]) {
        box(side*82-17,-152,34,153,15,'#264255');
        box(side*81-28,-28,56,32,9,'#3a5961');
      }
      at(0, -lift, 1, 0, ()=>{
        path('M-100 -62 Q-126 -212 -54 -232 Q60 -281 94 -178 L106 -67 L65 -66 Q59 -131 0 -130 Q-56 -128 -65 -62 Z','#314f60');
        path('M-106 -141 Q-117 -259 -25 -250 Q77 -280 103 -162 Q83 -187 59 -149 Q49 -191 15 -181 Q-35 -203 -67 -166 Q-78 -132 -106 -141','#1c7971');
        for (let i=0;i<8;i++) circle(-81+i*23,-198-22*sin(i*.47),5,'#6fb890');
        star(0,-158,13,'#fedf8a');
      });
      if (phase === 'gap') {
        // A lifted paw demonstrates release. B dips it for a fresh tap.
        const beat = (t%2)/2;
        const liftPaw = variant==='A' ? ease((beat-.28)*3) : 1-Math.sin(Math.PI*beat)**6;
        at(-179,-195,1,0,()=>{
          circle(0,0,57,'#172647');
          box(-35,19,70,20,10,'#b87d46');
          box(-35,16-liftPaw*8,70,18,9,'#ffdc89');
          const y=1-liftPaw*26;
          oval(0,y,24,16,'#fff1d4');
          for(const n of [-1,0,1]) circle(n*14,y-13+Math.abs(n)*3,9,'#fff1d4');
          oval(0,y+2,12,8,'#f79684');
        });
        for (let i=0;i<3;i++) {
          const dx=-52+i*35+(now*24)%35;
          const c = '#ffdd76';
          line(dx-7,-70,dx+6,-57,7,c);
          line(dx-7,-44,dx+6,-57,7,c);
        }
      }
    });
  }

  function lantern(x,y,scale,light) {
    at(x,y,scale,.12*sin(4*now),()=>{
      glow(0,24,light,'#ffc767');
      line(-13,18,0,0,4,'#543452');
      line(13,18,0,0,4,'#543452');
      box(-19,13,38,48,12,'#ed8843');
      box(-14,18,28,37,9,'#fff8bd');
      box(-21,11,42,8,4,'#993d48');
      box(-22,53,44,9,4,'#993d48');
      star(0,36,11,'#ffb34b');
    });
  }

  // Two little cloud cats. Each paw can reach, carry or wave independently.
  function cat(x,y,scale,small,left,right,tilt,joy,walking) {
    const fur = small ? '#ffc072' : '#a9e5e0';
    const paw = small ? '#fff0c2' : '#eafff0';
    const scarf = small ? '#ae4477' : '#f05b58';
    const bounce = walking ? Math.abs(sin(now*7))*7 : 2+sin(now*3)*2;
    at(x,y,scale,tilt,()=>{
      for (const side of [-1,1]) {
        oval(side*24,-10-(walking?Math.max(0,side*sin(now*7))*16:0),18,12,paw);
      }
      ctx.translate(0,-bounce);
      at(-43,-36,1,.14*sin(now*4),()=>{
        path('M0 6 Q-52 -6 -36 -40 Q-25 -55 -18 -36 Q-22 -14 7 -20 Z',fur);
      });
      oval(0,-62,51,57,fur);
      oval(7,-54,32,39,paw);
      path('M-17 -88 Q-72 -100 -87 -75 L-75 -76 L-77 -65 Q-56 -79 -14 -72',scarf);
      box(-50,-109,104,29,14,scarf);
      circle(23,-91,6,'#ffd566');
      for (const side of [-1,1]) {
        at(side*41,-154,1,side*.26,()=>{
          path('M-24 13 Q-13 -75 0 -63 Q15 -64 27 12 Z',fur);
          path('M-13 0 L-2 -44 Q5 -38 15 0 Z','#ff9d86');
        });
      }
      oval(0,-141,71,56,fur);
      oval(6,-128,56,41,paw);
      for (const side of [-1,1]) {
        const ex = 7+side*25;
        if (joy || sin(now*1.91+(small?2:0))>.997) {
          line(ex-7,-136,ex,-143,5,'#262641');
          line(ex,-143,ex+7,-136,5,'#262641');
        } else {
          oval(ex,-139,7.5,11,'#202037');
          circle(ex+2,-143,2.7,'#ffffff');
        }
        oval(ex+side*10,-119,10,5,'#ff9985');
        const [hx,hy] = side===-1 ? left : right;
        line(side*38,-67,hx,hy,21,fur);
        circle(hx,hy,14,paw);
      }
      oval(8,-127,5,4,'#57354c');
      if (joy) oval(8,-114,9,8,'#9d4258');
      else {
        line(2,-118,8,-115,3,'#57354c');
        line(8,-115,14,-118,3,'#57354c');
      }
    });
  }

  function boat(p) {
    const size=1-.83*p;
    const x=432+418*p, y=410-86*p+4*sin(2*now);
    at(x,y,size,.035*sin(2*now),()=>{
      line(42,0,42,-222,7,'#753644');
      path('M49 -215 Q133 -166 138 -55 L49 -45 Z','#ffdd9c');
      path('M49 -179 Q97 -143 105 -81 L49 -75 Z','#e77a5e');
      path('M39 -222 L-29 -206 L39 -192 Z','#ed6870');
      cat(-19,-15,.56,true,[-94+23*sin(7*now),-118],[76,-64],0,true,false);
      path('M-115 -31 L136 -31 Q105 21 74 22 L-62 22 Q-90 22 -115 -31','#c25048');
      box(-119,-36,260,11,5,'#ffd684');
      for (let i=-1;i<=1;i++) circle(13+i*48,-7,8,'#ffd684');
      lantern(104,-83,.76,99);
    });
  }

  function draw() {
    if (phase === 'dark') {
      ctx.fillStyle='#060a19';
      ctx.fillRect(0,0,960,540);
      return;
    }
    const together = phase==='walk' || phase==='gap';
    const before = together || phase==='meet';
    const sailing = phase==='sail' || phase==='wave';
    const crossing = before ? 0 : phase==='light' ? ease((t-.8)/2.2) : 1;
    const journey = sailing ? 20 : phase==='light' || before ? 0 : leg*10 + (phase==='wobble'? t : 6+t);
    const scroll = steps*66 + crossing*900 + journey*55;
    const big = 265 + steps*26 - crossing*135;
    const close = together || (assisted && !sailing);
    const little = phase==='light' ? 869-408*crossing : big+(close?145:175);
    const walking = phase==='walk' || (phase==='light' && t>.8) || journey>0 && !sailing;
    const wave = sailing && (pulse>.1 || held);
    const wobble = phase==='wobble' && !assisted;
    const beam = phase==='beam' || phase==='light' || phase==='together';
    sky(scroll);
    bank(1160 - 815*ease((journey-17)/3),scroll);
    if (crossing<1) gate(720+(6-steps)*17-900*crossing,144*ease(t-1)*(phase==='light'?1:0));
    oval(big,397,85,13,'#154354');
    if (!sailing) oval(little,397,53,9,'#154354');
    const light = together ? 317 : 130;
    if (!sailing) glow(before ? big : little,342,light,'#ffd463');
    if (before) lantern(big-82,322,1,light*.56);
    const carry = !before && !sailing;
    const tilt = wobble ? .29*sin(t*4) : 0;
    const bigPaw = wave ? [84+27*sin(now*8),-140] : close ? [87,-48] : sailing ? [60,-40] : [74,-62];
    cat(big,395,1,false,before?[-82,-71]:[-55,-39],bigPaw,0,wave || beam,walking);
    if (!sailing) {
      const jump = phase==='gap' ? 12*Math.max(0,sin(now*4)) : phase==='beam'?17*Math.abs(sin(t*4)):0;
      const ask = phase==='together' && t>1;
      const paw = ask ? [-113,-117+19*sin(t*7)] : [-95,-81];
      const lift = phase==='beam' ? -121 : -74;
      cat(little,395-jump,.59,true,paw,[93,lift],tilt,beam,walking);
      if (carry) {
        const x = assisted ? big+87 : little+55+44*sin(tilt);
        const y = assisted ? 342 : 390-jump+lift*.59+55*sin(tilt);
        lantern(x,y,.83,130);
        if (ask) {
          // The small one reaches back for another turn with the lantern.
          at(little,195,.7,.06*sin(t*4),()=>{
            circle(0,0,52,'#fff2d4');
            circle(-16,56,9,'#fff2d4');
            lantern(0,-27,.86,36);
          });
        }
      }
      if (phase==='meet' || phase==='gap') {
        const x=big+(together?87:100), y=together?338:343;
        glow(x,y,42+10*sin(now*4),'#ffc976');
        star(x,y,14+4*sin(now*4));
      }
      if (phase==='walk' || (beam && phase!=='light')) heart((big+little)/2,205+5*sin(now*4),.92+.1*sin(now*4));
      if (wobble) {
        for (const side of [-1,1]) {
          star(little+side*75,250+9*sin(now*6),11);
          star(little+side*86,265+9*sin(now*6),6);
        }
      }
    } else {
      if (phase==='sail') boat(ease(t/13));
      // The boat slips behind a headland. Only a returning light remains.
      oval(978,313,174,66,'#114253');
      oval(939,270,80,92,'#114253');
      if (reply>=0) {
        const age=t-reply;
        const blink=Math.max(0,1-Math.abs(age-.25)*4,1-Math.abs(age-.86)*4);
        if (blink>0) {
          glow(808,292,45*blink,'#ffcd69');
          star(808,292,14*blink);
        }
      }
      if (wave) {
        for(let i=0;i<3;i++) star(big+115+i*21,228+i*12,6+4*sin(now*7+i));
      }
    }
    if (phase==='light' && t<.8) {
      ctx.fillStyle='rgba(6,10,25,'+(.93*(1-t/.8))+')';
      ctx.fillRect(0,0,960,540);
      glow(little,326,130,'#ffd467');
      star(little,326,20);
    }
  }

  return {get phase(){return phase;}, get blink(){return reply>=0;}, press, release, tick, draw, help};
}
