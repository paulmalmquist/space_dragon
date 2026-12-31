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
    "luke": ("Check the tousled fringe, lower lids and spacing between the front teeth at age 5½.",
             "Check the size of the hands, the shoulder plates and the fit around a young child’s neck."),
    "paul": ("Compare the hairline, eye reflections and smile creases in front and side light.",
             "Check the collar, glove articulation and the weight of the engineering armor."),
    "maria": ("Check the part, brows, smile and cheek color. Turn to see how the hair sits against the jaw.",
              "Check the purple panels and how the neckline and shoulders meet."),
    "luna": ("Compare the shared face with the pigtail version. Check the ponytail and neckline in profile.",
             "Check the pink armor, wrist detail and joint clearance."),
    "lyla": ("Compare the shared face with the high ponytail version. Check how the ties meet the hair.",
             "Inspect the collar and scan equipment. The suit color is still undecided."),
}
labels=json.loads(args.labels.read_text(encoding="utf8")) if args.labels else {p.title():p.title() for p in roles}
assert set(labels)==set(p.title() for p in roles)
assert all(title.replace(" ", "").isalnum() for title in labels.values())
records = {}
notes = {}
for person, review in roles.items():
    for description, folder, look in zip(review, ["Everyday", "Suits"], ["everyday", "suit"]):
        key = person + "-" + look
        variants = ((key, "Portraits"), ("study-" + key, "Refined")) if args.labels else ((key,folder), ("study-"+key,"Studies"))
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
