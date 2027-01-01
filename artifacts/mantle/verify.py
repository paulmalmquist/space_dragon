from pathlib import Path
import json,csv,subprocess as sp,sys
p=Path(__file__).parent
folder=p/sys.argv[1]
rows=list(csv.DictReader((folder/'controls.csv').open()))
frames=list(csv.DictReader((folder/'frames.csv').open()))
keys=['hull','engine','weapon']
def hp(r):return [round(float(r[k]),2) for k in keys]
last=None
for r in rows:
 v=(hp(r),r['station'],r['complete'],r['folds'])
 if v!=last:print(r['frame'],*v,r['gain'])
 last=v
if 'encode' not in sys.argv:quit()
n=len(rows)
assert n==len(frames) and all(int(r['frame'])==i and int(frames[i]['frame'])==i for i,r in enumerate(rows))
assert all(f['dead']=='False' and f['comeback']=='False' and f['paused']=='False' for f in frames)
first=lambda pred:next(i for i,r in enumerate(rows) if pred(r))
walk=next(i for i,f in enumerate(frames) if f['cabin']=='True')
start=hp(rows[walk])
assert all(0<x<100 for x in start)
ch=[(0,'Incoming fire'),(walk,'Inside Evenfall')]
proof=dict(before=start,full=hp(rows[0]),repairs=[])
for i,(stat,title) in enumerate(zip(keys,['Hull plates','Engine flow','Weapon calibration'])):
 a=first(lambda r:r['station']==str(i+1))
 b=first(lambda r:r['station']==str(i+1) and r['complete']=='True')
 old,new=hp(rows[b-1])[i],hp(rows[b])[i]
 assert new>old and int(rows[b]['gain'])>0
 proof['repairs'].append(dict(system=stat,frame=b,before=old,after=new))
 ch.append((a,title))
jump=first(lambda r:r['station']=='5')
aligned=first(lambda r:r['station']=='5' and r['rings']=='000')
launch=first(lambda r:float(r['spool'])>0)
fold=first(lambda r:r['folds']=='1')
regroup=first(lambda r:r['folds']=='1' and float(r['regroup'])==0)
assert aligned<launch<fold<regroup<n-120 and rows[-1]['folds']=='1'
ch.extend([(jump,'Align the drive'),(launch,'Jump'),(fold+60,'The Broken Meridian')])
proof.update(end=hp(rows[-1]),length=n,alignment=aligned,launch=launch,fold=fold,regroup=regroup,chapters=ch)
print(proof)
(folder/'checks.json').write_text(json.dumps(proof,indent=2))
meta=';FFMETADATA1\ntitle=Evenfall | The Broken Meridian\n'
for (a,title),(b,_) in zip(ch,ch[1:]+[(n,'')]):
 meta+=f'[CHAPTER]\nTIMEBASE=1/60000\nSTART={a*1000}\nEND={b*1000}\ntitle={title}\n'
(folder/'chapters.txt').write_text(meta)
assert (folder/'mix.f32le').stat().st_size==6400*n
dest=folder/'Meridian.mp4'
sp.run(['ffmpeg','-v','error','-n','-i',folder/'Evenfall.silent.mp4','-f','f32le','-ar','48000','-ac','2','-i',folder/'mix.f32le','-f','ffmetadata','-i',folder/'chapters.txt','-map','0:v','-map','1:a','-map_metadata','2','-map_chapters','2','-c:v','copy','-c:a','aac','-b:a','224k','-movflags','+faststart',dest],check=True)
