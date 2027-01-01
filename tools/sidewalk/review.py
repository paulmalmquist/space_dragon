"""Locally decode each film at presentation speed. Mark cuts, stalls and irregular motion for visual review."""
import json
import subprocess as sp
import sys
import time
from pathlib import Path

import numpy as np


def inspect(video):
    metadata = json.loads(sp.check_output(['ffprobe','-v','error','-select_streams','v:0','-show_streams','-of','json',video]))['streams'][0]
    assert (metadata['width'],metadata['height'],metadata['r_frame_rate'],metadata['nb_frames'],metadata['duration']) == (1366,768,'30/1','900','30.000000')
    start = time.perf_counter()
    from PIL import Image
    delta = []
    # Preserve 6 Hz samples as each 10 s section plays. Keep the full width for
    # vehicle cameras. The walking cameras frame the action in the middle.
    driving = video.stem == 'Drive'
    w,h = (208,117) if driving else (148,118)
    sheet = Image.new("RGB",(6*w,10*h))
    old = None
    with sp.Popen(['ffmpeg','-hide_banner','-loglevel','error','-xerror','-re','-threads','2','-i',video,
                   '-vf','scale=384:216','-pix_fmt','rgb24','-f','rawvideo','pipe:1'], stdout=sp.PIPE) as p:
        for i in range(900):
            raw = p.stdout.read(384*216*3)
            frame_rgb=Image.frombytes('RGB',(384,216),raw)
            if i%5 == 2:
                col = (i%30)//5
                row = (i//30)%10
                thumb = frame_rgb if driving else frame_rgb.crop((66,8,318,209))
                sheet.paste(thumb.resize((w,h)),(col*w,row*h))
                if row==9 and col==5:
                    sheet.save(video.parent/f'seconds-{i//300}.jpg',quality=92)
            frame = np.asarray(frame_rgb.convert('L'),dtype=np.int16)
            if old is not None:
                diff = np.abs(frame-old)
                delta.append([i, diff.mean(), diff[45:156,130:254].mean(), diff[155:211,105:278].mean()])
            old = frame
        assert not p.stdout.read(1) and p.wait() == 0
    elapsed = time.perf_counter()-start
    changes = np.array(delta)
    np.savetxt(video.with_suffix('.motion.csv'), changes, fmt='%.5f', delimiter=',', header='frame,full,center,ground')
    print(video.stem, round(elapsed,2), 's, duplicate frames', int((changes[:,1] == 0).sum()),
          'peak frame IDs', [list(map(int,changes[np.argsort(-changes[:,col])[:6],0])) for col in (1,2,3)], flush=True)


if __name__ == '__main__':
    for arg in sys.argv[1:]:
        inspect(Path(arg))
