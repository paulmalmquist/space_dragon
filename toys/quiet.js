// Loud, Then Quiet. Only a unitless level crosses into this toy.
// The output graph starts at a synthesized sine. No microphone input here.
function quietToy() {
  const tau = Math.PI * 2;
  const clamp = n => Math.max(0, Math.min(1, n));
  const garden = [
    [118, 302, 1.03, 348], [289, 382, .83, 37], [480, 414, .98, 172],
    [671, 382, .88, 287], [842, 302, 1.04, 15]
  ];
  const melody = [392, 440, 523.25, 587.33, 659.25, 784, 880, 1046.5];
  let phase = 'paint', time = 0, paint = 0, still = 0, level = 0;
  let pulse = 0, shower = 10, singing = false, oscillator, volume, chimeAt = 0;

  function settle() {
    if (!oscillator) return;
    volume.gain.setTargetAtTime(0, audio.currentTime, .025);
    oscillator.stop(audio.currentTime + .16);
    oscillator = volume = undefined;
  }

  function hum() {
    if (!audio) return;
    if (!oscillator) {
      oscillator = audio.createOscillator();
      volume = audio.createGain();
      volume.gain.value = 0;
      oscillator.frequency.value = 293.66;
      oscillator.connect(volume).connect(audio.destination);
      oscillator.start();
    }
    // Keep the synthesized note soft, especially while the mic is open.
    const gain = (.012 + .058 * level) * (variant === 'A' ? .45 : 1);
    volume.gain.setTargetAtTime(gain, audio.currentTime, .09);
  }

  function burst() {
    shower = 0;
    if (time >= chimeAt) {
      [0, 2, 4, 6, 7].forEach((n, i) => tone(melody[n], .64, .045, i * .12));
      chimeAt = time + 1.1;
    }
  }

  function advance() {
    if (phase === 'paint') {
      paint = 8;
      phase = 'gold';
    } else if (phase === 'gold') {
      phase = 'bloom';
      settle();
      burst();
    }
  }

  function tick(dt, input = 0) {
    time += dt;
    shower += dt;
    pulse = Math.max(0, pulse - dt * 2.2);
    singing = input >= .15;
    level += (clamp(input) - level) * (1 - Math.exp(-dt * 14));
    if (phase === 'paint' && singing) {
      const old = Math.floor(paint);
      paint += dt;
      if (paint >= 8 - 1e-9) advance();
      else if (Math.floor(paint) > old) tone(melody[old], .32, .032);
    } else if (phase === 'gold') {
      hum();
      // Smooth only the animation. Five continuous seconds are required.
      still = singing ? 0 : still + dt;
      if (still >= 5 - 1e-9) advance();
    }
  }

  function arc(x, y, r, from, to, width, color) {
    ctx.beginPath();
    ctx.arc(x, y, r, from, to);
    ctx.lineWidth = width;
    ctx.lineCap = 'round';
    ctx.strokeStyle = color;
    ctx.stroke();
  }

  function star(x, y, r, color) {
    ctx.beginPath();
    for (let i = 0; i < 10; i++) {
      const a = i * tau / 10 - tau / 4, d = i % 2 ? r * .49 : r;
      ctx.lineTo(x + Math.cos(a) * d, y + Math.sin(a) * d);
    }
    ctx.closePath();
    ctx.fillStyle = color;
    ctx.fill();
  }

  function scenery() {
    const sky = ctx.createLinearGradient(0, 0, 0, 470);
    const sat = clamp(paint / 6);
    sky.addColorStop(0, 'hsl(237,' + (10 + 52 * sat) + '%,19%)');
    sky.addColorStop(.55, 'hsl(254,' + (6 + 44 * sat) + '%,51%)');
    sky.addColorStop(.9, 'hsl(355,' + (5 + 88 * sat) + '%,77%)');
    ctx.fillStyle = sky;
    ctx.fillRect(0, 0, 960, 540);
    for (let i = 0; i < 66; i++) {
      const x = (117 * i + 39) % 963, y = 10 + (i * i * 17) % 252;
      const r = 1.6 + .95 * Math.sin(time * 2 + i);
      if (i % 6 === 0) star(x, y, r * 3.3, '#fff9dc');
      else circle(x, y, r, '#fff9dc');
    }
    glow(807, 94, 98, '#ffe89b');
    ctx.beginPath();
    ctx.arc(807, 94, 42, -.47, 4.17);
    ctx.bezierCurveTo(770, 97, 834, 124, 844, 75);
    ctx.fillStyle = '#fff3bd';
    ctx.fill();

    const grass = (h, l) => 'hsl(' + h + ',' + (7 + 54 * clamp(paint / 4)) + '%,' + l + '%)';
    oval(315, 458, 531, 148, grass(188, 37));
    oval(877, 471, 396, 155, grass(183, 31));
    oval(105, 548, 502, 166, grass(175, 25));
    oval(792, 568, 612, 162, grass(191, 22));
    for (let i = 0; i < 79; i++) {
      const x = i * 89 % 966, y = 435 + i * i * 3 % 106;
      oval(x, y, 4 + i % 7, 3, grass(160, 32));
      if (i % 3 === 0) circle(x + 6, y - 5, 3, '#fff4b8');
    }
  }

  function flower([x, y, size, hue], i) {
    const awake = phase === 'bloom';
    const sleep = phase === 'gold' && still >= i + .45;
    const light = clamp((paint - [1.5, 4.5, 0, 6, 3][i]) / 1.4);
    const beat = Math.sin(time * 2.5 + i * 1.6);
    const hop = awake ? .4 + .6 * clamp(1 - shower / 2) : level;
    const green = 'hsl(161,' + (6 + 62 * light) + '%,56%)';
    const petals = 'hsl(' + hue + ',' + (5 + 87 * light) + '%,69%)';
    const center = 'hsl(48,' + (4 + 96 * light) + '%,81%)';
    ctx.save();
    ctx.translate(x, y);
    ctx.scale(size, size);
    line(0, 0, 0, 240, 12, green);
    for (const k of [-1, 1]) {
      ctx.save();
      ctx.translate(31 * k, 100 + k * 13);
      ctx.rotate(-k * .48);
      oval(0, 0, 39, 16, green);
      ctx.restore();
    }
    ctx.translate(beat * 4, sleep ? 11 : beat * 5 - Math.abs(beat) * hop * 39);
    ctx.rotate(.08 * beat + (sleep ? .21 : 0));
    const zoom = .82 + .18 * light + .08 * hop;
    ctx.scale(zoom, zoom);
    ctx.save();
    ctx.rotate(.07 * beat);
    for (let j = 0; j < 9; j++) {
      ctx.rotate(tau / 9);
      oval(0, -55, 24, 38, petals);
      oval(0, -67, 8, 16, '#ffffff38');
    }
    ctx.restore();
    circle(0, 4, 51, '#51254740');
    circle(0, 0, 50, center);
    const ink = '#2c2146';
    for (const k of [-1, 1]) {
      oval(k * 32, 9, 10, 6, '#fc84828f');
      if (sleep) arc(k * 20, -7, 8, .25, Math.PI - .25, 4, ink);
      else if (awake || Math.sin(time * 1.7 + i) > .985) {
        arc(k * 20, -4, 8, Math.PI + .2, tau - .2, 4, ink);
      } else {
        oval(k * 20, -7, 5.5, 8, ink);
        circle(k * 20 - 1, -10, 2, '#ffffff');
      }
    }
    if (singing && !awake) oval(0, 14, 7 + level * 4, 8 + level * 7, ink);
    else arc(0, 7, awake ? 14 : 10, .28, Math.PI - .28, 4, ink);
    ctx.restore();
  }

  function listen() {
    const mic = variant === 'A';
    const p = Math.max(level, pulse);
    const y = 171 + 5 * Math.sin(time * 2.3);
    glow(480, y, 139 + p * 64, '#9bfce5');
    circle(480, y, 72 + p * 10, '#182344');
    const mint = '#9cfde6';
    arc(480, y, 72 + p * 10, 0, tau, 5, mint);
    if (mic) {
      box(461, y - 48, 38, 67, 19, mint);
      for (let j = 0; j < 3; j++) line(470, y - 32 + j * 10, 490, y - 32 + j * 10, 4, '#182344');
      arc(480, y, 31, 0, Math.PI, 6, mint);
      line(480, y + 31, 480, y + 46, 6, mint);
      line(465, y + 46, 495, y + 46, 6, mint);
    } else {
      // A springy button and a dipping fingertip model the hold.
      const dip = 14 * (singing ? 1 : Math.pow(.5 + .5 * Math.sin(time * 3.6), 2));
      box(440, y + 20, 80, 24, 12, '#278e91');
      box(440, y + 6 + dip, 80, 24, 12, mint);
      box(458, y - 49 + dip, 18, 51, 9, '#fff5d2');
      box(458, y - 49 + dip, 55, 24, 12, '#fff5d2');
      for (let i = 0; i < 3; i++) {
        box(474 + 13 * i, y - 36 + dip, 13, 18 - i * 2, 7, '#fff5d2');
      }
      line(462, y - 37 + dip, 448, y - 25 + dip, 13, '#fff5d2');
    }
    // Pulses travel inward. Width follows the live level.
    for (let j = 0; j < 4; j++) {
      const t = (time * .9 + j / 4) % 1;
      ctx.save();
      ctx.globalAlpha = Math.sin(Math.PI * t) * (.6 + .4 * p);
      for (const a of [0, Math.PI]) {
        arc(480, y, 93 + 183 * (1 - t), a - .34, a + .34, 6 + p * 12, mint);
      }
      ctx.restore();
    }
  }

  function goldenNote() {
    const y = 213 + 5 * Math.sin(time * 2.1);
    const scale = .83 + .12 * level + pulse * .02;
    const gold = '#ffd05e', ink = '#563140';
    glow(480, y - 27, 147 + level * 133, '#ffbd43');
    ctx.save();
    ctx.translate(476, y);
    ctx.scale(scale, scale);
    box(32, -137, 22, 143, 11, gold);
    ctx.beginPath();
    ctx.moveTo(38, -133);
    ctx.bezierCurveTo(70, -162, 107, -98, 134, -123);
    ctx.bezierCurveTo(112, -49, 67, -107, 38, -83);
    ctx.fillStyle = gold;
    ctx.fill();
    oval(-7, 0, 62, 53, gold);
    for (const k of [-1, 1]) {
      arc(-7 + k * 24, -14, 9, .15, Math.PI - .15, 5, ink);
      oval(-7 + k * 38, 8, 10, 6, '#ff8971');
    }
    // The note models a hush, even when the room is still loud.
    oval(-7, 12, 9, 11, ink);
    const shh = 5 * Math.sin(time * 3.8);
    box(-18, 7 + shh, 22, 61, 11, '#fff8dd');
    box(-18, 40 + shh, 48, 32, 15, '#fff8dd');
    ctx.restore();
    for (let i = 0; i < 5; i++) {
      const x = 480 + (i - 2) * 82, top = 43 + (i - 2) ** 2 * 6;
      star(x, top, 27, '#ffffff4f');
      star(x, top, 27 * clamp(still - i), '#fff5ac');
    }
  }

  function fireworks() {
    for (let i = 0; i < 66; i++) {
      const t = ((shower + (i % 6) * .045) % 4) / 4;
      const x = 480 + Math.sin(i * 2.4) * t * 730;
      const y = 280 - (650 + i % 4 * 74) * t + t * t * 1030;
      star(x, y, (4 + i % 11) * Math.sin(Math.PI * t), gardenColor(i));
    }
    glow(480, 147, 154, '#ffed9d');
    star(480, 147, 83 + 6 * Math.sin(time * 3), '#fff19d');
    for (const k of [-1, 1]) arc(480 + k * 19, 146, 8, Math.PI + .2, tau - .2, 5, '#413051');
    arc(480, 153, 12, .2, Math.PI - .2, 4, '#413051');
  }

  function gardenColor(i) {
    return 'hsl(' + garden[i % 5][3] + ',98%,76%)';
  }

  return {
    get phase() { return phase; },
    press(key) {
      if (key !== 'act') return;
      pulse = 1;
      if (phase === 'bloom') burst();
    },
    release() {},
    tick,
    draw() {
      ctx.save();
      scenery();
      garden.forEach(flower);
      if (phase === 'paint') listen();
      else if (phase === 'gold') goldenNote();
      else fireworks();
      ctx.restore();
    },
    help: advance,
    stop: settle
  };
}
