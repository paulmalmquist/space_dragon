from pathlib import Path

from stage import q,sha
import os,json,sys,shutil
out=q/'Final'
ev=json.loads((q/'pass1/proof.json').read_text())
match=json.loads((out/'match.json').read_text())
assert len(json.loads((out/'verified-packets.json').read_text()))==ev['length']
download=Path('C:/Users/paulm/Downloads/Evenfall - LIFELIKE walkthrough')
download.mkdir(exist_ok=True)
paths=['Evenfall.mp4','Hyperspace.mp4','chapters.js','Watch.html']
for name in paths:
    src=out/name
    dst=download/name
    if not dst.exists():shutil.copyfile(src,dst)
    assert sha(dst)==sha(src)
def timing(frame):
    return f"{int(frame//3600):02}:{(frame//60)%60:02}.{round((frame%60)*1000/60):03}"
session=json.loads((q/'pass1/session.json').read_text())
assets=json.loads((q/'baseline.json').read_text())
proof={n:sha(download/n) for n in paths}
report=f"""# Evenfall | Inside the dragon

**Reviewed local capture** · LIFELIKE · December 29, 2026

Open Watch.html in Edge for the complete film with a chapter list. Evenfall.mp4 plays the same walkthrough at normal speed. Hyperspace.mp4 starts at the approach to the drive and continues to the last frame. Both use the game soundtrack.

## Recording

Recorded in Dogfight on Windows with Unity {session['version']}, {session['gpu']}, {session['graphics']}. {session['width']} × {session['height']}, {ev['length']:,} frames at a fixed 60 Hz, 48 kHz stereo. Capture speed does not measure live frame rates.

The combined build uses source 23a414ff from the lenovo/shared-cast session. The developer stamp shows a644fb2, the base revision. A private copy loads Dogfight directly with a local recording component. It supplies scripted Unity keyboard and mouse input, reads the rendered frames and captures the in-game audio mix. The original game assemblies and packed assets stayed intact. The cabin, station moves, puzzles and automatic switch to exterior flight all run in game. No changes to character animation, puzzle state, time order or the camera path were made in editing. 

The first 51 seconds use take two to put the controls at Lyla’s and Luna’s stations in clear view. That recording lost focus and paused after the exterior wake, so the film switches to take one at 00:51.000, ten frames before the drive opens. All ring movements, ignition, the entire jump and the return to combat come from that single continuous recording. Camera rotation matched at the join and camera position differed by {match['positionGapMm']:.3f} mm. Both takes have identical source audio through the join. The full soundtrack is from take one. Every encoded picture in both videos matches its source frame. No paused frames were used.

Maria is shown from behind as she works the shield yoke. The recording uses the normal heads-up display, including interaction prompts and the development build label.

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

The repairs are console demonstrations. All three systems were already at full strength, so none gained health. The game reported hull values of {ev['hull'][0]:g} to {ev['hull'][1]:g} during the run. The motion of the ship across the jump was {ev['travel']:.2f} world units between successive frames, including normal travel. The jump count ended at one. The cooldown is a separate gameplay timer.

## Checks and build details

Use the private scripts in C:/Projects/sd-flyer/artifacts/crossing. With the same build, an exclusive Windows player slot and an unused take name, use take.ps1 for the capture. The final film can be recreated from the existing two source recordings with join.py. Use join.py decode to repeat the decode and Edge checks. The recording uses -enableBoarding -cleanHud in a window. The pass1 and pass2 folders hold the review logs, frame and input tables and actor samples. The Final folder contains the synced media, join information, hashes and stream checks. The combined game is maintained separately. No tracked files changed for this video.
"""
(out/'receipt.md').write_text(report,encoding='utf-8')
(download/'Recording notes.md').write_text(report,encoding='utf8')
(out/'delivery.json').write_text(json.dumps(dict(files=proof,original=assets,session=session,events=ev),indent=2))
print(download,proof)
