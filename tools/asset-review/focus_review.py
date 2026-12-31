"""Publish nothing. Place the two private eye studies beside the matched controls."""
import json,base64,hashlib,sys,re,shutil
from pathlib import Path
root=Path(sys.argv[1]).resolve(strict=True)
study=Path(sys.argv[2]).resolve(strict=True)
tools=Path(__file__).resolve().parent
target=root/'Face test'
dest=target/'Models'
dest.mkdir(exist_ok=True,parents=True)
records={}
notes={}
for look in ('everyday','suit'):
    key='luke-'+look
    file='photo-5-'+look+'.glb'
    for revised,folder in ((False,root/'Anatomy'),(True,study)):
        model=folder/file
        raw=model.read_bytes()
        sha=hashlib.sha256(raw).hexdigest()
        entry={'path':file,'hash':sha}
        if revised:
            shutil.copy2(model,target/file)
            script=b'window.glbBytes="'+base64.b64encode(raw)+b'";\n'
            (dest/('study-'+key+'.js')).write_bytes(script)
            records['study-'+key]=entry
        else:
            control=root/'Models'/('study-'+key+'.js')
            assert base64.b64decode(control.read_bytes().split(b'"')[1],validate=True)==raw
            records[key]=dict(entry,script='../Models/'+control.name)
    notes[key]='Check the gaze, cheek lift and tooth spacing. The Blender still uses different lighting and skin shading.'
index='window.focusStudy=true;window.portrait=true;window.labels={Luke:"Photo 5"};\n'
index+='window.inspection='+json.dumps(records)+';\nwindow.notices='+json.dumps(notes)+';\n'
(dest/'index.js').write_text(index,encoding='utf8')
html=(tools/'index.html').read_text(encoding='utf8')
html=re.sub(r'<nav [^>]+>.*?</nav>', '<nav aria-label="One study"><button data-name="Luke">Photo 5</button></nav>',html)
(target/'Compare.html').write_text(html,encoding='utf8')
shutil.copy2(root/'Models/studio.js',dest/'studio.js')
shutil.copy2(root/'Models/THREE-LICENSE.txt',dest/'THREE-LICENSE.txt')
print('Verified two original controls and fitted both outfit studies')
