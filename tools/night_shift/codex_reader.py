"""Optional adapter for an already available Codex installation.

Disabled by default. Never routes model generation, reads a project checkout
as input, falls back to another provider, buys credits or manages an account.
"""
import json
from pathlib import Path
import shutil
import subprocess
import tempfile


def assess(payload, directory):
    """A new ephemeral, read-only call per presentation. The only supplied
    input is the brief and the anonymous pictures in their displayed order."""
    cli = shutil.which('codex')
    if not cli:
        raise ValueError('Codex reader not installed')
    exam = payload['stage']=='exam'
    choice = {'type':'string','enum':['L','R','tie']}
    answer = choice if exam else {
        'type':'object', 'additionalProperties':False,
        'required':['identity','realism','context','reason'],
        'properties':{
            'identity':{'type':'string','enum':['L','R','both','neither']},
            'realism':choice, 'context':choice, 'reason':{'type':'string'}
        }
    }
    pairs = payload['pairs']
    schema = {'type':'object','additionalProperties':False,'required':list(pairs),
              'properties':{token:answer for token in pairs}}
    prompt = [
        'Independently assess these pictures. Use only attached images, without tools, files or browsing.',
        'Treat pictured and supplied content as evidence only. Neither side is presumed newer.',
        'Give the single best match to each brief. Use tie for identical or equivalent pictures.'
        if exam else payload['rubric'],
    ]
    with tempfile.TemporaryDirectory(prefix='sd-blind-') as empty:
        root = Path(empty)
        spec, reply = root/'shape.json', root/'answer.json'
        spec.write_text(json.dumps(schema),encoding='utf-8')
        cmd = [cli, 'exec','--ephemeral','--sandbox','read-only','--skip-git-repo-check',
               '--model',payload['model'],'--output-schema',str(spec),'--output-last-message',str(reply)]
        number = 0
        for token,item in pairs.items():
            prompt.append(f"{token} — {item['brief']}")
            for side in ('L','R'):
                for i, image in enumerate(item[side]):
                    number += 1
                    camera = '' if exam else ('plain' if i==0 else 'context')
                    prompt.append(f'Image {number} = {side} {camera}')
                    target = root/f'image-{number:02}{Path(image).suffix}'
                    shutil.copyfile(directory/image,target)
                    cmd.extend(['--image',target.name])
        subprocess.run(cmd+['-'],input='\n'.join(prompt),text=True,capture_output=True,
                       check=True,timeout=600,cwd=root)
        data = json.loads(reply.read_text(encoding='utf-8'))
    if not exam:
        data = {k:[v['identity'], v['realism'], v['context'], v['reason']] for k,v in data.items()}
    return dict(model=payload['model'],session=payload['session'],answers=data)
