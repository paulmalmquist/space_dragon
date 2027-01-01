from pathlib import Path
import sys,os,re,json,csv,hashlib,subprocess as sp,math,array,shutil
from stage import q,sha
out=q/sys.argv[1]
def read(name):
    with (out/name).open('r',encoding='utf8') as file:return list(csv.DictReader(file))
def evidence():
    frames=read('frames.csv')
    action=read('controls.csv')
    video=json.loads((out/'streams.json').read_text())[0]
    n=len(frames)
    assert n==video['end']==len(action) and video['start']==0 and n>3600
    assert all(int(f['frame'])==i==int(c['frame'])==int(f['tape']) and f['mask']==c['keys'] for i,(f,c) in enumerate(zip(frames,action)))
    assert all(f[k]=='False' for f in frames for k in ('paused','dead','comeback','won'))
    assert all(f['crew']=='5' for f in frames if 130<=int(f['frame'])<3300)
    def first(predicate):return next(i for i,a in enumerate(action) if predicate(a))
    solved={k:first(lambda a:a['station']==str(k) and a['complete']=='True') for k in (1,2,3)}
    assert action[solved[1]]['placed']=='7'
    alignment=first(lambda a:a['station']=='5' and a['aligned']=='True' and a['rings']=='000' and a['cursor']=='3')
    launch=first(lambda a:float(a['cooldown'])>0)
    fold=first(lambda a:a['folds']=='1')
    assert all(a['keys']=='0' for a in action[launch+1:])
    regroup=next(i for i in range(fold,n) if float(action[i]['regroup'])==0)
    endwake=next(i for i in range(fold,n) if float(action[i]['wake'])==0)
    distance=math.dist(*[[float(action[i][k]) for k in ('px','py','pz')] for i in (fold-1,fold)])
    assert frames[90]['mask']=='1' and frames[780]['mask']=='8192' and frames[3070]['mask']=='131072'
    assert 0<solved[1]<solved[2]<solved[3]<alignment<launch<fold<endwake<regroup<n-120
    assert distance>2395 and abs(fold-launch-48)<3 and abs(endwake-fold-60)<3 and abs(regroup-fold-360)<3
    assert all(f['cabin']=='False' for f in frames[fold+2:]) and all(a['folds']=='1' for a in action[fold:])
    assert max(float(f['wz']) for f in frames)>5.8 and max(float(f['yaw']) for f in frames)>55 and min(float(f['yaw']) for f in frames)<-60
    check=dict(length=n,elapsed=n/60,video=video,solve=solved,aligned=alignment,launch=launch,fold=fold,travel=distance,wakeEnds=endwake,regroupEnds=regroup,postRegroup=(n-regroup)/60,gain=[action[i]['gain'] for i in solved.values()],hull=[min(float(f['hull']) for f in frames),max(float(f['hull']) for f in frames)])
    print(json.dumps(check),flush=True)
    (out/'proof.json').write_text(json.dumps(check,indent=2))
    return check
def chapter_data(ev):
    jumps=3000
    ch=[]
    def at(f,t,d):
        ch.append(dict(frame=f,title=t,detail=d))
    at(0,'Approach','Enter the dragon from the flight view.')
    at(122,'Paul at the helm','Step back from the pilot’s chair to see Paul at work.')
    at(297,'Maria on shields','Turn to starboard and follow her hands on the shield yoke.')
    at(570,'Down the aisle','Walk around the pilot’s seat to the port repair bay.')
    at(778,'Hull repair','Match the three plates to their sockets.')
    at(1190,'Lyla','Look up from the hull console to the port station.')
    at(1398,'Luna','Turn across the aisle to the starboard station.')
    at(1686,'Engine repair','Rotate the pipe sections to connect the two ends.')
    at(2190,'Luke','Walk aft and turn to the last crew station on the left.')
    at(2538,'Weapon calibration','Turn each dial until it meets its target.')
    at(jumps,'Hyperspace controls','Approach the drive and align all three rings.')
    at(ev['aligned'],'Jump ready','The drive is aligned. Watch for ignition and the change to exterior view.')
    at(ev['fold']+65,'Return to flight','The wake fades as the enemies regroup.')
    tour=dict(frames=ev['length'],fps=60,jumpStart=jumps,chapters=ch)
    assert all(ch[i]['frame']<ch[i+1]['frame'] for i in range(len(ch)-1))
    ((out if out.name=='pass2' else q)/'chapters.js').write_text('window.tour = '+json.dumps(tour,indent=2,ensure_ascii=False)+';\n',encoding='utf-8')
    metadata=';FFMETADATA1\ntitle=Evenfall | Inside the dragon\n'
    for i,c in enumerate(ch):
        stop=ch[i+1]['frame'] if i+1<len(ch) else tour['frames']
        metadata+=f"[CHAPTER]\nTIMEBASE=1/60000\nSTART={c['frame']*1000}\nEND={stop*1000}\ntitle={c['title']}\n"
    (out/'chapter.ffmeta').write_text(metadata,encoding='utf8')
    return tour
def sound(n):
    audio=out/'mix.f32le'
    assert audio.stat().st_size==n*6400
    wave=array.array('f')
    with audio.open('rb') as f:wave.fromfile(f,1600*n)
    peak=max(abs(max(wave)),abs(min(wave)))
    assert peak>.001 and math.isfinite(peak)
    pre=min(1,.935/peak)
    print('Mix peak',peak,'gain',pre)
    return ['-f','f32le','-ar','48000','-ac','2','-i',audio],['-af',f'volume={pre:.9f}','-c:a','aac','-b:a','224k']
def ff(*args):
    sp.run(['ffmpeg','-nostdin','-loglevel','error','-xerror','-n',*args],check=True)
def deliver(ev,tour):
    n=ev['length']
    dest=out if out.name=='pass2' else q
    main=dest/'Evenfall.mp4'
    clip=dest/'Hyperspace.mp4'
    silent=out/'Evenfall.silent.mp4'
    jump=tour['jumpStart']
    if not main.exists():
        aud,settings=sound(n)
        ff('-i',silent,*aud,'-f','ffmetadata','-i',out/'chapter.ffmeta','-map','0:v:0','-map','1:a:0','-map_metadata','2','-map_chapters','2','-c:v','copy',*settings,'-movflags','+faststart',main)
    if not clip.exists():
        ff('-ss',str(jump/60),'-i',main,'-map','0:v:0','-map','0:a:0','-map_chapters','-1','-c','copy','-metadata','title=Evenfall | Hyperspace','-movflags','+faststart',clip)
    for movie,expect in [(main,n),(clip,n-jump)]:
        data=json.loads(sp.check_output(['ffprobe','-v','error','-show_streams','-show_format','-show_chapters','-of','json',movie]))
        (out/(movie.stem+'.probe.json')).write_text(json.dumps(data,indent=1))
        vid,aud=data['streams'][:2]
        print(movie.name,vid['codec_name'],vid['width'],vid['height'],vid['nb_frames'],len(data['chapters']),vid['duration'],aud['duration'],aud['sample_rate'],flush=True)
        assert vid['codec_name']=='h264' and vid['avg_frame_rate']=='60/1' and aud['codec_name']=='aac' and aud['sample_rate']=='48000'
        assert abs(float(vid['duration'])-expect/60)<.02 and abs(float(aud['duration'])-expect/60)<.04
        if movie==main:assert int(vid['nb_frames'])==n and len(data['chapters'])==len(tour['chapters'])
        ff('-threads','3','-i',movie,'-map','0:v','-map','0:a','-f','null','-')
        print(sha(movie),flush=True)
def stills(ev):
    samples=[200,406,655,750,870,1070,1252,1302,1365,1462,1515,1588,1831,1985,2315,2360,2440,2755,3098,3262,ev['aligned']+50,ev['launch']+26,ev['fold']+4,ev['fold']+27,ev['regroupEnds']+60]
    img=out/'sheet.jpg'
    if not img.exists():
        expr='+'.join('eq(n\\,'+str(i)+')' for i in samples)
        ff('-threads','3','-i',out/'Evenfall.silent.mp4','-vf',f'select={expr},scale=400:225,tile=5x5','-q:v','2','-frames:v','1',img)
if __name__=='__main__':
    ev=evidence()
    tour=chapter_data(ev)
    if 'stills' in sys.argv:stills(ev)
    else:deliver(ev,tour)
