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
    delta = []
    old = None
    with sp.Popen(['ffmpeg','-hide_banner','-loglevel','error','-xerror','-re','-threads','2','-i',video,
                   '-vf','scale=384:216','-pix_fmt','gray','-f','rawvideo','pipe:1'], stdout=sp.PIPE) as p:
        for i in range(900):
            raw = p.stdout.read(384*216)
            frame = np.frombuffer(raw, dtype=np.uint8).reshape(216,384).astype(np.int16)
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
