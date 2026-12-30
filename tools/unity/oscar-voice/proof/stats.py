"""Summarize flight telemetry. Timing runs use wall time, film timings use captured frame time."""
from pathlib import Path
import sys,math,csv,statistics,json
folder=Path(sys.argv[1]).resolve()
frames=list(csv.DictReader((folder/'flight.csv').open()))
events=list(csv.DictReader((folder/'events.csv').open()))
film=(folder/'streams.json').is_file()
result=dict(x.split('=') for x in (folder/'result.txt').read_text().split())
delta=sorted(float(x['ms']) for x in frames[1:])
opened=frames[0]['location']
rolled=max(abs(float(x['roll'])) for x in frames)
closed=frames[-1]['location']
keyed=[x for x in frames if x['right']=='True']
def rotation(a,b):
    v=sum(float(a['q'+i])*float(b['q'+i]) for i in 'xyzw')
    return round(math.degrees(2*math.acos(min(1,abs(v)))),3)
def clock(x):
    return int(x['frame'])/60.0 if film else float(x['wall'] if 'wall' in x else x['elapsed'])
def delay(x,y):
    if x is not None and y is not None:return round((clock(y)-clock(x))*1000,2)
cue=[]
for n in range(5):
    group=[x for x in events if int(x['command'])==n]
    def first(k):return next((x for x in group if x['event']==k),None)
    if not group: continue
    req=first('requested')
    end=first('speech-end')
    decoded=first('recognized') or first('mismatch')
    answer=first('reply')
    pilot=first('pilot')
    audible=None
    if pilot and answer and 'endMs' in pilot:
        audible=round(delay(pilot,answer)+float(answer['onsetMs'])-float(pilot['endMs']),2)
    f=int(req['frame'])
    accepted=int(frames[f]['accepted'])
    p=next((x for x in frames[f:] if int(x['accepted']) > accepted),None)
    cue.append(dict(command=n,at=round(clock(req),3),exact=first('recognized') is not None,
        recognitionMs=delay(end,decoded),firstReplyClipMs=delay(end,answer),speechEndToAudiblePcmMs=audible,
        acceptanceMs=delay(end,p),decodeToAcceptanceMs=delay(decoded,p),
        action=p['action'] if p else None))
report=dict(summary=result,
    kind='film' if film else 'wall',
    pilotRequests=cue,
    start=opened,finish=closed,
    maxRoll=rolled,keyFrames=len(keyed),
    manualDegrees=rotation(keyed[0],keyed[-1]) if keyed else None,
    accepted=int(frames[-1]['accepted']),completed=int(frames[-1]['completed']),
    states=sorted(set(x['state'] for x in frames)),offCockpit=sum(x['cockpit']!='True' for x in frames),
    paused=sum(x['paused']=='True' for x in frames),unfocused=sum(x['focus']!='True' for x in frames),
    managedDiffMB=round((int(result['managedFinal'])-int(result['managedInitial']))/1048576,3),
    unityAllocatedDiffMB=round((int(result['allocatedFinal'])-int(result['allocatedInitial']))/1048576,3))
if not film:
    report.update(fps=round(1000/statistics.mean(delta),3),p50=statistics.median(delta),p95=delta[math.ceil(.95*len(delta))-1],peak=max(delta),over33=sum(d>33 for d in delta))
print(json.dumps(report,indent=1))
(folder/'metrics.json').write_text(json.dumps(report,indent=1))
