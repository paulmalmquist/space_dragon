"""Package a private offline viewer for ten local static GLB files. No game or network."""
from pathlib import Path
import argparse
import base64
import json
import hashlib
import subprocess
import shutil

here = Path(__file__).resolve().parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("root", type=Path)
parser.add_argument("--modules", type=Path, default=here.parents[1] / "node_modules")
args = parser.parse_args()
root = args.root.resolve(strict=True)
lib = args.modules.resolve(strict=True)
dest = root / "Models"
dest.mkdir(exist_ok=True)
roles = {
    "luke": ("Check the cheeks, hairline and proportions against age 5½.",
             "Check the size of the hands, the shoulder plates and the fit around a young child’s neck."),
    "paul": ("Inspect the eyes, jawline and the shape of the fingers.",
             "Check the collar, glove articulation and the weight of the engineering armor."),
    "maria": ("Inspect the eyes, hair silhouette and transition from jaw to neck.",
              "Check the purple panels and how the neckline and shoulders meet."),
    "luna": ("Check the cheeks, hair and child proportions in profile.",
             "Check the pink armor, wrist detail and joint clearance."),
    "lyla": ("Compare the eyes, jaw and hair with Luna to see how distinct they look.",
             "Inspect the collar and scan equipment. Lyla’s color is still undecided."),
}
records = {}
notes = {}
for person, review in roles.items():
    for description, folder, look in zip(review, ["Everyday", "Suits"], ["everyday", "suit"]):
        key = person + "-" + look
        for model, source in ((key, folder), ("study-" + key, "Studies")):
            path = root / source / (key + ".glb")
            raw = path.read_bytes()
            assert raw[:4] == b"glTF" and int.from_bytes(raw[8:12], "little") == len(raw)
            doc = json.loads(raw[20:20 + int.from_bytes(raw[12:16], "little")])
            assert not doc.get("animations")
            assert all("uri" not in obj for group in ("buffers", "images") for obj in doc.get(group, []))
            records[model] = {"path": path.relative_to(root).as_posix(), "hash": hashlib.sha256(raw).hexdigest()}
            notes[key] = description
            (dest / (model + ".js")).write_bytes(b'window.glbBytes="' + base64.b64encode(raw) + b'";\n')
(dest / "index.js").write_text("window.inspection=" + json.dumps(records) +
                                ";\nwindow.notices=" + json.dumps(notes) + ";\n", encoding="utf8")
shutil.copyfile(lib / "three/LICENSE", dest / "THREE-LICENSE.txt")
# Bundle the local viewer library so a file URL needs no server or network access.
program = """
const [lib,src,out]=process.argv.slice(1)
const {rolldown}=await import(lib+'/rolldown/dist/index.mjs')
const bundle=await rolldown({
 input:src,
 plugins:[{name:'local-three',resolveId(id){
   if(id==='three')return new URL(lib+'/three/build/three.module.js').pathname.replace(/^\\/(.:)/,'$1')
   if(id.startsWith('three/addons/'))return new URL(lib+'/three/examples/jsm/'+id.slice(13)).pathname.replace(/^\\/(.:)/,'$1')
 }}]
})
await bundle.write({file:out,format:'iife',minify:true})
await bundle.close()
"""
subprocess.run(["node", "--input-type=module", "-e", program, lib.as_uri(), str(here/"studio.js"),
                str(dest/"studio.js")], check=True)
shutil.copyfile(here / "index.html", root / "Family.html")
print(len(records), "local 3D files indexed")
