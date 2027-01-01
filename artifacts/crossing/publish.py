from stage import q,sha
import os,json,sys,shutil
out=q/sys.argv[1]
ev=json.loads((out/'proof.json').read_text())
download=Path('C:/Users/paulm/Downloads/Evenfall - LIFELIKE walkthrough')
download.mkdir(exist_ok=True)
paths=['Evenfall.mp4','Hyperspace.mp4','chapters.js','Watch.html']
for name in paths:
    src=(out if out.name=='pass2' else q)/name
    dst=download/name
    if not dst.exists():shutil.copyfile(src,dst)
    assert sha(dst)==sha(src)
def timing(frame):
    return f"{int(frame//3600):02}:{(frame//60)%60:02}.{round((frame%60)*1000/60):03}"
session=json.loads((out/'session.json').read_text())
assets=json.loads((q/'baseline.json').read_text())
proof={n:sha(download/n) for n in paths}
report=f"""# Evenfall | Inside the dragon

**Reviewed local capture** · LIFELIKE · December 29, 2026

Open Watch.html in Edge for the complete film with a chapter list. Evenfall.mp4 plays the same continuous take. Hyperspace.mp4 starts at the approach to the drive and continues to the last frame. Both use the game soundtrack.

## Recording

Recorded in Dogfight on Windows with Unity {session['version']}, {session['gpu']}, {session['graphics']}. {session['width']} × {session['height']}, {ev['length']:,} frames at a fixed 60 Hz, 48 kHz stereo. Capture speed does not measure live frame rates.

The LIFELIKE build came from the separate lenovo/shared-cast session. The source revision for the combined build is 23a414ff on lenovo/shared-cast. The development overlay shows the base project revision a644fb2. A private copy loads Dogfight directly with a local recording component. It supplies scripted Unity keyboard and mouse input, reads the rendered frames and captures the in-game audio mix. The original game assemblies and packed assets stayed intact. The cabin, station moves, puzzles and automatic switch to exterior flight all run in game. No changes to character animation, puzzle state, time order or the camera path were made in editing. The session is an offline review, with no publication or approval implied.

## Timecodes in the full film

| Time | Observed event |
|---|---|
| {timing(90)} | G opens the cabin. |
| {timing(ev['solve']['1'])} | All three hull plates fit their sockets. |
| {timing(ev['solve']['2'])} | The engine pipe path connects. |
| {timing(ev['solve']['3'])} | All three weapon dials match. |
| {timing(3000)} | The short replay starts here. |
| {timing(3070)} | 5 selects the drive. |
| {timing(ev['aligned'])} | All three rings align and the jump arms. |
| {timing(ev['launch'])} | Space engages the drive. No input follows. |
| {timing(ev['fold'])} | The ship jumps and the game returns to exterior flight. |
| {timing(ev['wakeEnds'])} | The wake ends. |
| {timing(ev['regroupEnds'])} | The enemy regroup timer reaches zero. |
| {timing(ev['length'])} | Recording ends after another {ev['postRegroup']:.2f} seconds of flight. |

The repairs are console demonstrations. The game reported hull values of {ev['hull'][0]:g} to {ev['hull'][1]:g} during the run. The motion of the ship across the jump was {ev['travel']:.2f} world units between successive frames, including normal travel. The jump count ended at one. The cooldown is a separate gameplay timer.

## Reproduction

Use the private scripts in C:/Projects/sd-flyer/artifacts/crossing. With the same build, an exclusive Windows player slot and an unused take name, run take.ps1, post.py and check.cjs. The recording uses -enableBoarding -cleanHud in a window. The review logs, frame and control CSVs, actor samples, audio and stream checks are in the {out.name} folder. The combined game is maintained separately. No tracked files changed for this video.
"""
(out/'receipt.md').write_text(report,encoding='utf-8')
(download/'Viewing notes.txt').write_text(report,encoding='utf-8-sig')
(out/'delivery.json').write_text(json.dumps(dict(files=proof,original=assets,session=session,events=ev),indent=2))
print(download,proof)
