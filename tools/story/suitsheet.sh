#!/bin/bash
cd /home/claude/story
for w in "$@"; do nice -n 3 blender -b --factory-startup -P tools/suit_view.py -- $w 2>&1 | grep -E "Error|Trace|line "; done
python3 - "$@" <<'P'
import sys
from PIL import Image
w=sys.argv[1:]; s=Image.new('RGB',(480*2*len(w),640))
for i,n in enumerate(w):
    for j in range(2): s.paste(Image.open(f'/home/claude/story/work/suit-{n}-{j}.jpg'),(480*(2*i+j),0))
s.save('/tmp/suits.jpg',quality=88)
P
