from stage import *
run=q/'bench'
run.mkdir(exist_ok=True)
w=(q/'Tour.cs').read_text()
w=w.replace('OfflineFilm.StartProbeMix();','').replace('if(!timed)Capture();','').replace('CloseHumPipe(humPipe);log.Dispose();','').replace('Probe?2200:5400','1677')
w=w[:w.index('            if(!timed)\n            {\n                screen=')]+w[w.index('            if(!timed||fixedRoute)'):]
(run/'Tour.cs').write_text(w)
rsp=run/'bench.rsp'
rsp.write_text((q/'observer.rsp').read_text().replace((q/'Tour.cs').as_posix(),(run/'Tour.cs').as_posix()).replace((q/(dll+'.dll')).as_posix(),(run/(dll+'.dll')).as_posix()))
sp.run([sdk/'dotnet.exe',sdk/'sdk/8.0.318/Roslyn/bincore/csc.dll','-noconfig','@'+str(rsp)],cwd=run,check=True)
managed=player/data/'Managed'
game='SpaceDragon.Dogfight.dll'
observer=dll+'.dll'
assert all((managed/f).stat().st_nlink==1 and sha(managed/f)==sha(q/f) for f in [game,observer])
assert sha(src/data/'Managed'/game)==json.loads((q/'baseline.json').read_text())[str(Path(data)/'Managed'/game)]
try:
    shutil.copyfile(run/observer,managed/observer)
    for label,origin in [('stock',src/data/'Managed'),('mantle',q)]:
        dest=run/label
        dest.mkdir()
        shutil.copyfile(origin/game,managed/game)
        print(label,sha(managed/game),flush=True)
        sp.run([player/'SpaceDragonStory.exe','-screen-width','1600','-screen-height','900','-screen-fullscreen','0','-cleanHud','-enableBoarding','-logFile',dest/'run.log'],cwd=player,env={**os.environ,'SD_PHASE0_OUTPUT':str(dest),'MANTLE_PROBE':'1'},timeout=120,check=True)
        assert (dest/'frames.csv').exists()
finally:
    for f in (game,observer): shutil.copyfile(q/f,managed/f)
