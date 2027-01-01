from pathlib import Path
import json,subprocess as sp,shutil,hashlib
p=Path(__file__).parent/'main'
f=p/'Meridian.mp4'
d=Path.home()/'Downloads'/'Evenfall - The Broken Meridian'
d.mkdir(exist_ok=True)
checks=json.loads((p/'checks.json').read_text())
def verify(f):
    data=json.loads(sp.check_output(['ffprobe','-v','error','-show_streams','-show_chapters','-of','json',f]))
    v,a=data['streams'][:2]
    assert v['codec_name']=='h264' and a['codec_name']=='aac'
    assert abs(float(v['duration'])-float(a['duration']))<.05
    print(f.name,v['nb_frames'],v['duration'],len(data['chapters']))
    return int(v['nb_frames'])
assert verify(f)==checks['length']
if not (d/f.name).exists():shutil.copyfile(f,d/f.name)
def sha(file):
    with file.open('rb') as s:return hashlib.file_digest(s,'sha256').hexdigest()
assert sha(d/f.name)==sha(f)
print(sha(f))
for name,start,end in [('Incoming fire',0,11),('Jump and arrival',59,None)]:
    out=d/(name+'.mp4')
    if not out.exists():
        sp.run(['ffmpeg','-v','error','-n','-ss',str(start),'-i',f,*(['-t',str(end-start)] if end else []),'-map','0:v','-map','0:a','-map_chapters','-1','-c','copy','-movflags','+faststart',out],check=True)
    verify(out)
for t in [1.6,10,27,42,55,68,71,77]:
    sp.run(['ffmpeg','-v','error','-threads','2','-ss',str(t),'-i',f,'-frames:v','1','-q:v','2','-y',p/(str(t)+'.jpg')],check=True)
