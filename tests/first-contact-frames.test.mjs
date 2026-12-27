import test from 'node:test';
import assert from 'node:assert/strict';
import { checkPod, compareSlot } from '../tools/unity/check-first-contact-frames.mjs';

function frame() {
  return {width:320, height:180, data:Buffer.alloc(320*180*3)};
}

test('a cyan label outside the reveal camera target cannot stand in for the actual pod', () => {
  const image = frame();
  image.data.fill(Buffer.from([0,220,255]), 0, 300);
  assert.throws(() => checkPod(image), /No visible cyan pod/);
  const offset = (image.width * 110 + 155) * 3;
  image.data.fill(Buffer.from([0,220,255]), offset, offset + 30);
  assert.equal(checkPod(image), 10);
});

test('a moving light or a single replacement does not count for both shelves', () => {
  const a = frame(), b = frame();
  const boxes = [[.1,.1,.3,.9],[.7,.1,.9,.9]];
  b.data.fill(255, 0, 90);
  assert.throws(() => compareSlot(a,b,boxes), /furniture anchors/);
  for(const x of [40,235]) {
    const offset = (a.width * 50 + x) * 3;
    b.data.fill(255, offset, offset+120);
    if(x === 40) assert.throws(() => compareSlot(a,b,boxes), /furniture anchors/);
  }
  assert.deepEqual(compareSlot(a,b,boxes), {inside:[40,40],outside:30,total:320*180});
  b.data.fill(255, 0, 300);
  assert.throws(() => compareSlot(a,b,boxes), /room changed outside/);
});
