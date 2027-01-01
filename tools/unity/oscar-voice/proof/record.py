"""Only run after acquiring the exclusive player slot."""
import os,sys,subprocess as sp
from pathlib import Path
from sink import Stream,Q
src=Path(sys.argv[1]).resolve(strict=True)
label,mode=sys.argv[2:]
assert label.isalnum() and mode in ('film','timing','baseline')
assert src.parent.parent==Q and src.is_file() and src.suffix.lower()=='.exe'
out=Q/label
log=Q/(label+'.log')
assert not log.exists()
out.mkdir()
env=dict(os.environ,OSCAR_PROOF=str(out),OSCAR_MODE=mode)
film=mode=='film'
if film:
    st=Stream(out)
    env['REEL_PIPE']=st.pipe
args=[src,'-oscarCockpit','-screen-width','1280' if film else '1366','-screen-height','720' if film else '768','-screen-fullscreen','0','-logFile',log]
res=sp.run(args,cwd=src.parent,env=env,timeout=420)
if not (out/'result.txt').exists():
    raise RuntimeError(f'player exited {res.returncode}, see {log}')
print((out/'result.txt').read_text(),flush=True)
assert not res.returncode
if film:
    st.worker.join(50)
    if st.err:raise st.err
    raw=out/'mix.f32le'
    assert not st.worker.is_alive() and st.frames*6400==raw.stat().st_size and st.frames>0
    movie=out/'Oscar.mp4'
    sp.run(['ffmpeg','-hide_banner','-v','error','-nostdin','-n','-i',out/'Oscar.silent.mp4','-f','f32le','-ar','48000','-ac','2','-i',raw,'-c:v','copy','-c:a','aac','-b:a','192k','-movflags','+faststart',movie],check=True)
    print(movie)
stats=Q/'stats.py'
if stats.exists():sp.run([sys.executable,'-B',stats,out],check=True)
