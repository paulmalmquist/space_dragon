import hashlib, os, math, csv, subprocess as sp, shutil, json, sys, re
from pathlib import Path
q=Path(__file__).parent.resolve()
one,two=q/'pass1',q/'pass2'
out=q/'Final'
out.mkdir(exist_ok=True)
switch=3060
fps=60
samples=6400
def run(*args):
    return sp.run(list(args),cwd=out,check=True,creationflags=sp.BELOW_NORMAL_PRIORITY)
def sha(p):
    with open(p,'rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def rows(folder,stem):return list(csv.DictReader((folder/(stem+'.csv')).read_text().splitlines()))
def validate():
    f1,f2=rows(one,'frames'),rows(two,'frames')
    c1,c2=rows(one,'controls'),rows(two,'controls')
    assert len(f1)==len(f2)==len(c1)==len(c2)==4002
    assert f2[3745]['paused']=='True' and f2[3744]['paused']=='False'
    assert all(f[k]=='False' for f in f2[:switch]+f1[switch:] for k in ('paused','dead','comeback','won'))
    assert all(f['focus']=='True' for f in f2[:switch]+f1[switch:])
    assert all(f['crew']=='5' for f in f2[160:switch])
    assert all(f['nearby']=='0' for f in f2[1252:1371]+f2[1460:1595]+f2[2315:2444])
    assert all(f1[i][k]==f2[i][k] for i in range(3030,3744) for k in ['cabin','station','mask','fov','crew','yaw','pitch','cqx','cqy','cqz','cqw'])
    assert all(c1[i][k]==c2[i][k] for i in range(3745) for k in ['station','cursor','complete','held','placed','rings','aligned','cooldown','disruption','spool','wake','folds','regroup','px','py','pz','gain'])
    gap=math.dist(*[[float(f[switch][k]) for k in ['cx','cy','cz']] for f in (f1,f2)])
    assert gap<.001
    print('Camera difference in mm',round(gap*1000,3),flush=True)
    for f in ('session.json','streams.json'):
        assert json.loads((one/f).read_text())==json.loads((two/f).read_text())
    for path in [one,two]:
        assert not re.search(r'Exception:|Shader error|Shader .* is not supported|error CS\d+', (path/'run.log').read_text(errors='replace'))
    for name in ['check.cjs','Watch.html','chapters.js']:
        if not (out/name).exists():shutil.copyfile(q/name,out/name)
    first=(one/'mix.f32le').read_bytes()
    second=(two/'mix.f32le').read_bytes()
    assert len(first)==len(second)==4002*samples
    idx=switch*samples
    same=first[:idx]==second[:idx]
    print('Bit-identical audio through the match',same,flush=True)
    if not same:
        assert first[idx-3200:idx+3200]==second[idx-3200:idx+3200] or all(abs(a-b)<.0005 for a,b in zip(memoryview(first[idx-3200:idx+3200]).cast('f'),memoryview(second[idx-3200:idx+3200]).cast('f')))
    (out/'match.json').write_text(json.dumps(dict(frame=switch,seconds=51,positionGapMm=gap*1000,identicalAudio=same,walk='pass2 frames 0 through 3059',drive='pass1 frames 3060 through 4001',rejected='pass2 focus lost frame 3745 after the jump'),indent=2))
    if not same:
        (out/'match.f32le').write_bytes(second[:idx]+first[idx:])
    return same
def ff(*args):
    run('ffmpeg','-v','error','-nostdin','-xerror','-n',*args)
def make(same):
    full=out/'Evenfall.mp4'
    if not (out/'walk.mp4').exists():
        ff('-i',two/'Evenfall.silent.mp4','-map','0:v:0','-frames:v',str(switch),'-c:v','copy','walk.mp4')
    if not (out/'drive.mp4').exists():
        ff('-ss','51','-i',one/'Evenfall.silent.mp4','-map','0:v:0','-c:v','copy','drive.mp4')
    (out/'parts.txt').write_text("ffconcat version 1.0\nfile walk.mp4\nduration 51\nfile drive.mp4\n")
    if not full.exists():
        aud=['-i',q/'Evenfall.mp4'] if same else ['-f','f32le','-ar','48000','-ac','2','-i',out/'match.f32le']
        settings=['-c:a','copy'] if same else ['-c:a','aac','-b:a','224k']
        ff('-f','concat','-auto_convert','0','-i','parts.txt',*aud,'-f','ffmetadata','-i',one/'chapter.ffmeta','-map','0:v:0','-map','1:a:0','-map_metadata','2','-map_chapters','2','-c:v','copy',*settings,'-movflags','+faststart',full)
    if not (out/'Hyperspace.mp4').exists():
        ff('-ss','50','-i',full,'-map','0:v:0','-map','0:a:0','-map_chapters','-1','-c','copy','-metadata','title=Evenfall | Hyperspace','-movflags','+faststart','Hyperspace.mp4')
def packets(movie):
    result=json.loads(sp.check_output(['ffprobe','-v','error','-select_streams','v:0','-show_packets','-show_data_hash','sha256','-show_entries','packet=pts_time,data_hash','-of','json',movie]))
    packets=sorted((float(p['pts_time']),p['data_hash']) for p in result['packets'])
    assert all(abs(t-i/fps)<.00001 for i,(t,h) in enumerate(packets))
    return [h for t,h in packets]
def verify():
    movie=out/'Evenfall.mp4'
    clip=out/'Hyperspace.mp4'
    actual=packets(movie)
    assert len(actual)==4002
    assert actual==packets(two/'Evenfall.silent.mp4')[:switch]+packets(one/'Evenfall.silent.mp4')[switch:]
    assert packets(clip)==actual[3000:]
    print('All 4002 frame hashes and times matched. The 1002-frame replay matches the full film.',flush=True)
    for p,n in [(movie,4002),(clip,1002)]:
        info=json.loads(sp.check_output(['ffprobe','-v','error','-show_streams','-show_format','-show_chapters','-of','json',p]))
        (out/(p.stem+'.probe.json')).write_text(json.dumps(info,indent=2))
        v,a=info['streams'][:2]
        assert a['codec_name']=='aac' and a['sample_rate']=='48000' and a['channels']==2 and abs(float(a['duration'])-n/fps)<.02
        assert v['codec_name']=='h264' and v['avg_frame_rate']=='60/1' and int(v['nb_frames'])==n and float(v['duration'])==n/fps
        assert len(info['chapters'])==(13 if n==4002 else 0)
        print(p.name,n,v['duration'],a['duration'],sha(p),flush=True)
    (out/'verified-packets.json').write_text(json.dumps(actual))
def finalcheck():
    for p in [out/'Evenfall.mp4',out/'Hyperspace.mp4']:
        ff('-threads','3','-i',p,'-map','0:v','-map','0:a','-f','null','-')
    run('node','check.cjs')
    print('Verified decoded video and sound. Tested in Edge.',flush=True)
if __name__=='__main__':
    if 'decode' in sys.argv:finalcheck()
    else:
        same=validate()
        if 'prepare' not in sys.argv:make(same);verify()
