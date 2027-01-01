from sink import *
from stage import player
def run():
    label=sys.argv[1]
    assert re.fullmatch('[A-Za-z0-9]+',label)
    out=Q/label
    out.mkdir(exist_ok=False)
    exe=player/'SpaceDragonStory.exe'
    assert exe.exists()
    cmd=[str(exe),'-screen-width','1600','-screen-height','900','-screen-fullscreen','0','-cleanHud','-enableBoarding','-logFile',str(out/'run.log')]
    if label.startswith("probe"):
        os.environ["MANTLE_PROBE"]="1"
        cmd[2]="960"
        cmd[4]="540"
    sink=Stream(out)
    child=sp.run(cmd,cwd=player,env={**os.environ,'SD_PHASE0_OUTPUT':str(out),'REEL_PIPE':sink.pipe},timeout=490)
    sink.worker.join(3 if not sink.frames else 18)
    if sink.err:raise sink.err
    check(child.returncode==0,child.returncode)
    check(not sink.worker.is_alive(),'encoder')
    check((out/'mix.f32le').stat().st_size==sink.frames*6400,'sample count')
    log=(out/'run.log').read_text(encoding='utf8',errors='replace')
    print([s for s in log.splitlines() if 'WATCHCREW' in s or 'Exception:' in s or 'error CS' in s or 'Shader error' in s][-12:])
    print('Recorded',sink.frames,'frames',flush=True)
if __name__=='__main__':run()
