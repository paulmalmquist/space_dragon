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
parser.add_argument("--labels",type=Path,help="Local review titles indexed by wardrobe slot")
parser.add_argument("--modules", type=Path, default=here.parents[1] / "node_modules")
args = parser.parse_args()
root = args.root.resolve(strict=True)
lib = args.modules.resolve(strict=True)
dest = root / "Models"
dest.mkdir(exist_ok=True)
roles = {
    "luke": ("Check the fringe, tooth spacing and smile at age 5½. Try side light.",
             "Check the size of the hands, the shoulder plates and the fit around a young child’s neck."),
    "paul": ("Check the jaw, neck and cheek shading. Press B to compare at the same angle.",
             "Check the collar, exposed hands and the fit of the chest plates."),
    "maria": ("Check the smile, tooth edges and skin under side light. Turn to inspect the hair against the jaw.",
              "Turn to see how the hair falls over the shoulder and meets the collar."),
    "luna": ("Compare the two expressions on the shared face. Check the wisps in profile.",
             "Check the pink armor and the fit at the elbows, knees and neck."),
    "lyla": ("Check the opposite smile pull, hairline and balance of the two tails.",
             "Inspect the collar and shoulder plates. The suit color is still undecided."),
}
labels=json.loads(args.labels.read_text(encoding="utf8")) if args.labels else {p.title():p.title() for p in roles}
assert set(labels)==set(p.title() for p in roles)
assert all(title.replace(" ", "").isalnum() for title in labels.values())
records = {}
notes = {}
for person, review in roles.items():
    for description, folder, look in zip(review, ["Everyday", "Suits"], ["everyday", "suit"]):
        key = person + "-" + look
        variants = ((key, "Natural"), ("study-" + key, "Anatomy")) if args.labels else ((key,folder), ("study-"+key,"Studies"))
        for model, source in variants:
            leaf = key if not args.labels else labels[person.title()].lower().replace(" ","-")+"-"+look
            path = root / source / (leaf + ".glb")
            raw = path.read_bytes()
            assert raw[:4] == b"glTF" and int.from_bytes(raw[8:12], "little") == len(raw)
            doc = json.loads(raw[20:20 + int.from_bytes(raw[12:16], "little")])
            assert not doc.get("animations")
            assert all("uri" not in obj for group in ("buffers", "images") for obj in doc.get(group, []))
            records[model] = {"path": path.relative_to(root).as_posix(), "hash": hashlib.sha256(raw).hexdigest()}
            notes[key] = description if args.labels else "Check the face and the outfit from multiple angles."
            (dest / (model + ".js")).write_bytes(b'window.glbBytes="' + base64.b64encode(raw) + b'";\n')
(dest / "index.js").write_text("window.portrait="+json.dumps(bool(args.labels))+";window.labels="+json.dumps(labels)+";\nwindow.inspection=" + json.dumps(records) +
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
